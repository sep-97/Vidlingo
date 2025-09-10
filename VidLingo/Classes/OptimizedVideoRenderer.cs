using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FFMpegCore;
using FFMpegCore.Enums;
using FFMpegCore.Arguments;
using Microsoft.Maui.Controls;

namespace VidLingo.Classes
{
    /// <summary>
    /// بهینه‌ساز رندرینگ ویدیو با پشتیبانی کامل از کدک‌ها و شتاب سخت‌افزاری
    /// </summary>
    public class OptimizedVideoRenderer : IDisposable
    {
        private readonly ConcurrentQueue<VideoFrame> _frameBuffer;
        private readonly string _videoPath;
        private readonly int _maxBufferSize;
        private readonly object _lockObject = new object();
        
        private CancellationTokenSource _renderCts = null!;
        private Task _bufferTask = null!;
        private IMediaAnalysis _mediaInfo = null!;
        private bool _isInitialized;
        private bool _disposed;

        // تنظیمات عملکرد
        private readonly VideoRendererSettings _settings;

        public OptimizedVideoRenderer(string videoPath, VideoRendererSettings? settings = null)
        {
            _videoPath = videoPath ?? throw new ArgumentNullException(nameof(videoPath));
            _settings = settings ?? VideoRendererSettings.Default;
            _frameBuffer = new ConcurrentQueue<VideoFrame>();
            _maxBufferSize = _settings.BufferSize;
            
            DebugHelper.LogInfo($"OptimizedVideoRenderer created for: {videoPath}");
        }

        public async Task<bool> InitializeAsync()
        {
            if (_isInitialized) 
            {
                DebugHelper.LogInfo("OptimizedVideoRenderer already initialized");
                return true;
            }

            try
            {
                DebugHelper.LogInfo($"Initializing video renderer for: {_videoPath}");
                
                // بررسی وجود فایل
                if (!File.Exists(_videoPath))
                {
                    DebugHelper.LogError($"Video file not found: {_videoPath}");
                    return false;
                }

                DebugHelper.LogInfo("Starting FFProbe analysis...");
                
                // تجزیه و تحلیل ویدیو
                _mediaInfo = await FFProbe.AnalyseAsync(_videoPath);
                
                DebugHelper.LogInfo($"FFProbe analysis completed. Video streams count: {_mediaInfo?.VideoStreams?.Count ?? 0}");
                
                if (_mediaInfo?.VideoStreams?.Count == 0)
                {
                    DebugHelper.LogError("No video streams found in the file");
                    return false;
                }

                var videoStream = _mediaInfo?.PrimaryVideoStream;
                if (videoStream == null)
                {
                    DebugHelper.LogError("Primary video stream is null");
                    return false;
                }

                DebugHelper.LogVideoInfo($"Video Analysis:");
                DebugHelper.LogVideoInfo($"  Duration: {_mediaInfo?.Duration}");
                DebugHelper.LogVideoInfo($"  Codec: {videoStream.CodecName}");
                DebugHelper.LogVideoInfo($"  Resolution: {videoStream.Width}x{videoStream.Height}");
                DebugHelper.LogVideoInfo($"  Frame Rate: {videoStream.FrameRate}");
                DebugHelper.LogVideoInfo($"  Bit Rate: {videoStream.BitRate}");

                _isInitialized = true;
                DebugHelper.LogInfo("Video renderer initialized successfully");
                return true;
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Failed to initialize video renderer: {ex.Message}", ex);
                return false;
            }
        }

        public async Task StartRenderingAsync(TimeSpan startPosition = default, CancellationToken cancellationToken = default)
        {
            if (!_isInitialized)
            {
                var initialized = await InitializeAsync();
                if (!initialized) return;
            }

            _renderCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            
            // شروع buffering در background
            _bufferTask = Task.Run(() => BufferFramesAsync(startPosition, _renderCts.Token), _renderCts.Token);
            
            DebugHelper.LogInfo($"Started rendering from position: {startPosition}");
        }

        private async Task BufferFramesAsync(TimeSpan startPosition, CancellationToken cancellationToken)
        {
            var primaryVideoStream = _mediaInfo?.PrimaryVideoStream;
            if (primaryVideoStream == null)
            {
                DebugHelper.LogError("Cannot start buffering: Primary video stream is null");
                return;
            }

            var frameRate = primaryVideoStream.FrameRate;
            var frameInterval = TimeSpan.FromSeconds(1.0 / frameRate);
            var currentPosition = startPosition;
            var tempDirectory = Path.Combine(Path.GetTempPath(), "VidLingo_Frames");

            try
            {
                // ایجاد پوشه موقت
                if (!Directory.Exists(tempDirectory))
                    Directory.CreateDirectory(tempDirectory);

                while (!cancellationToken.IsCancellationRequested && currentPosition < (_mediaInfo?.Duration ?? TimeSpan.Zero))
                {
                    // محدود کردن اندازه بافر
                    if (_frameBuffer.Count >= _maxBufferSize)
                    {
                        await Task.Delay(50, cancellationToken);
                        continue;
                    }

                    try
                    {
                        var frameData = await ExtractOptimizedFrameAsync(currentPosition, tempDirectory, cancellationToken);
                        if (frameData != null)
                        {
                            _frameBuffer.Enqueue(frameData);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        DebugHelper.LogWarning($"Failed to extract frame at {currentPosition}: {ex.Message}");
                    }

                    currentPosition = currentPosition.Add(frameInterval);
                }
            }
            catch (OperationCanceledException)
            {
                DebugHelper.LogInfo("Frame buffering cancelled");
            }
            finally
            {
                // پاکسازی فایل‌های موقت
                CleanupTempDirectory(tempDirectory);
            }
        }

        private async Task<VideoFrame?> ExtractOptimizedFrameAsync(TimeSpan position, string tempDirectory, CancellationToken cancellationToken)
        {
            var frameFileName = $"frame_{position.TotalMilliseconds:0}.jpg";
            var framePath = Path.Combine(tempDirectory, frameFileName);

            try
            {
                DebugHelper.LogInfo($"Extracting frame at position: {position} to {framePath}");
                
                // حذف فایل قبلی اگر وجود دارد
                if (File.Exists(framePath))
                {
                    File.Delete(framePath);
                    DebugHelper.LogInfo($"Deleted existing frame file: {framePath}");
                }
                
                // تشخیص کدک و دریافت تنظیمات بهینه
                var codec = CodecManager.DetectVideoCodec(_videoPath);
                var optimizationSettings = CodecManager.GetOptimizationSettings(codec);

                // استفاده از FFMpeg.SnapshotAsync با اسکیل بهینه
                var scaleSize = ParseScale(optimizationSettings.Scale);
                
                var arguments = new List<IArgument>
                {
                    new SeekArgument(position),
                    new FrameOutputCountArgument(1),
                    new VerboseArgument()
                };

                var options = new SnapshotOptions
                {
                    Size = scaleSize
                };

                DebugHelper.LogInfo($"Using codec: {codec}, scale: {scaleSize.Width}x{scaleSize.Height}, position: {position}");

                // استخراج frame با error handling بهتر
                var result = await FFMpeg.SnapshotAsync(_videoPath, framePath, options, cancellationToken);
                DebugHelper.LogInfo($"FFMpeg.SnapshotAsync completed for position: {position}. Success: {result}");

                // بررسی موفقیت آمیز بودن استخراج
                if (result && File.Exists(framePath) && new FileInfo(framePath).Length > 0)
                {
                    var frameData = await File.ReadAllBytesAsync(framePath, cancellationToken);
                    DebugHelper.LogInfo($"Successfully extracted frame: {frameData.Length} bytes");
                    return new VideoFrame
                    {
                        Position = position,
                        ImageData = frameData,
                        FilePath = framePath
                    };
                }
                else
                {
                    DebugHelper.LogWarning($"Frame file not created or empty: {framePath}");
                    return CreateFallbackFrame(position);
                }
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Error extracting frame at {position}: {ex.Message}", ex);
                return CreateFallbackFrame(position);
            }
        }

        private VideoFrame CreateFallbackFrame(TimeSpan position)
        {
            try
            {
                DebugHelper.LogInfo($"Creating fallback frame for position: {position}");
                var fallbackImageData = CreateFallbackImage();
                return new VideoFrame
                {
                    Position = position,
                    ImageData = fallbackImageData,
                    FilePath = null
                };
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Failed to create fallback frame: {ex.Message}", ex);
                return new VideoFrame
                {
                    Position = position,
                    ImageData = new byte[0],
                    FilePath = null
                };
            }
        }

        private byte[] CreateFallbackImage()
        {
            // ایجاد یک تصویر ساده 100x100 پیکسل (BMP format)
            var width = 100;
            var height = 100;
            var imageSize = width * height * 3; // RGB
            var bmpHeader = new byte[]
            {
                0x42, 0x4D, // BM
                0x36, 0x00, 0x03, 0x00, // File size (54 + imageSize)
                0x00, 0x00, 0x00, 0x00, // Reserved
                0x36, 0x00, 0x00, 0x00, // Data offset
                0x28, 0x00, 0x00, 0x00, // Header size
                0x64, 0x00, 0x00, 0x00, // Width
                0x64, 0x00, 0x00, 0x00, // Height
                0x01, 0x00, // Planes
                0x18, 0x00, // Bits per pixel
                0x00, 0x00, 0x00, 0x00, // Compression
                0x00, 0x00, 0x03, 0x00, // Image size
                0x13, 0x0B, 0x00, 0x00, // X pixels per meter
                0x13, 0x0B, 0x00, 0x00, // Y pixels per meter
                0x00, 0x00, 0x00, 0x00, // Colors used
                0x00, 0x00, 0x00, 0x00  // Colors important
            };

            var imageData = new byte[54 + imageSize];
            Array.Copy(bmpHeader, 0, imageData, 0, 54);
            
            // پر کردن با رنگ خاکستری
            for (int i = 54; i < imageData.Length; i += 3)
            {
                imageData[i] = 128;     // B
                imageData[i + 1] = 128; // G
                imageData[i + 2] = 128; // R
            }

            return imageData;
        }

        private System.Drawing.Size ParseScale(string scale)
        {
            try
            {
                var parts = scale.Split(':');
                if (parts.Length == 2 && 
                    int.TryParse(parts[0], out var width) && 
                    int.TryParse(parts[1], out var height))
                {
                    return new System.Drawing.Size(width, height);
                }
            }
            catch
            {
                // نادیده گرفتن خطا و بازگشت به اندازه پیش‌فرض
            }
            
            return new System.Drawing.Size(854, 480); // اندازه پیش‌فرض
        }

        private string GetOptimalScale()
        {
            var videoStream = _mediaInfo?.PrimaryVideoStream;
            if (videoStream == null) return "854:480";
            
            var originalWidth = videoStream.Width;
            var originalHeight = videoStream.Height;

            // محاسبه اندازه بهینه بر اساس resolution اصلی
            if (originalWidth > 1920 || originalHeight > 1080)
            {
                return "1280:720"; // HD برای ویدیوهای 4K
            }
            else if (originalWidth > 1280 || originalHeight > 720)
            {
                return "854:480"; // SD برای ویدیوهای HD
            }
            else
            {
                return $"{originalWidth}:{originalHeight}"; // حفظ اندازه اصلی
            }
        }

        public Task<ImageSource?> GetFrameAsync(TimeSpan targetPosition, CancellationToken cancellationToken = default)
        {
            VideoFrame? closestFrame = null;
            var minTimeDiff = TimeSpan.MaxValue;

            // پیدا کردن نزدیک‌ترین فریم در بافر
            while (_frameBuffer.TryDequeue(out var frame))
            {
                var timeDiff = TimeSpan.FromTicks(Math.Abs((frame.Position - targetPosition).Ticks));
                if (timeDiff < minTimeDiff)
                {
                    minTimeDiff = timeDiff;
                    closestFrame?.Dispose(); // آزادسازی فریم قبلی
                    closestFrame = frame;
                }
                else
                {
                    frame.Dispose(); // آزادسازی فریم‌های غیرضروری
                }
            }

            if (closestFrame?.ImageData != null)
            {
                try
                {
                    var stream = new MemoryStream(closestFrame.ImageData);
                    var imageSource = ImageSource.FromStream(() => stream);
                    return Task.FromResult<ImageSource?>(imageSource);
                }
                catch (Exception ex)
                {
                    DebugHelper.LogError($"Error creating ImageSource: {ex.Message}", ex);
                }
                finally
                {
                    closestFrame.Dispose();
                }
            }

            return Task.FromResult<ImageSource?>(null);
        }

        public void Stop()
        {
            _renderCts?.Cancel();
            _bufferTask?.Wait(1000); // انتظار 1 ثانیه برای تمام شدن
            
            // پاکسازی بافر
            while (_frameBuffer.TryDequeue(out var frame))
            {
                frame.Dispose();
            }
            
            DebugHelper.LogInfo("Video rendering stopped");
        }

        private void CleanupTempDirectory(string directory)
        {
            try
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
            catch (Exception ex)
            {
                DebugHelper.LogWarning($"Failed to cleanup temp directory: {ex.Message}");
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            Stop();
            _renderCts?.Dispose();
            _disposed = true;
            
            DebugHelper.LogInfo("OptimizedVideoRenderer disposed");
        }

        // خصوصیات عمومی
        public TimeSpan Duration => _mediaInfo?.Duration ?? TimeSpan.Zero;
        public bool IsInitialized => _isInitialized;
        public string VideoPath => _videoPath;
        public IMediaAnalysis MediaInfo => _mediaInfo;
    }

    /// <summary>
    /// تنظیمات رندرر ویدیو
    /// </summary>
    public class VideoRendererSettings
    {
        public bool UseHardwareAcceleration { get; set; } = true;
        public int BufferSize { get; set; } = 15;
        public int ThreadCount { get; set; } = Environment.ProcessorCount;
        public bool OptimizeForSpeed { get; set; } = true;
        public bool PreloadFrames { get; set; } = true;

        public static VideoRendererSettings Default => new VideoRendererSettings();

        public static VideoRendererSettings HighQuality => new VideoRendererSettings
        {
            UseHardwareAcceleration = true,
            BufferSize = 30,
            OptimizeForSpeed = false
        };

        public static VideoRendererSettings HighSpeed => new VideoRendererSettings
        {
            UseHardwareAcceleration = true,
            BufferSize = 10,
            OptimizeForSpeed = true
        };
    }

    /// <summary>
    /// کلاس فریم ویدیو
    /// </summary>
    public class VideoFrame : IDisposable
    {
        public TimeSpan Position { get; set; }
        public byte[]? ImageData { get; set; }
        public string? FilePath { get; set; }

        public void Dispose()
        {
            ImageData = null;
            
            // حذف فایل موقت
            if (!string.IsNullOrEmpty(FilePath) && File.Exists(FilePath))
            {
                try
                {
                    File.Delete(FilePath);
                }
                catch
                {
                    // نادیده گرفتن خطا در حذف فایل
                }
            }
        }
    }
}
