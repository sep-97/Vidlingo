using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FFMpegCore;
using FFMpegCore.Enums;
using FFMpegCore.Arguments;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;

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
        
        private CancellationTokenSource _renderCts;
        private Task _bufferTask;
        private IMediaAnalysis _mediaInfo;
        private bool _isInitialized;
        private bool _disposed;

        // تنظیمات عملکرد
        private readonly VideoRendererSettings _settings;

        public OptimizedVideoRenderer(string videoPath, VideoRendererSettings settings = null)
        {
            _videoPath = videoPath ?? throw new ArgumentNullException(nameof(videoPath));
            _settings = settings ?? VideoRendererSettings.Default;
            _frameBuffer = new ConcurrentQueue<VideoFrame>();
            _maxBufferSize = _settings.BufferSize;
            
            DebugHelper.LogInfo($"OptimizedVideoRenderer created for: {videoPath}");
        }

        public async Task<bool> InitializeAsync()
        {
            if (_isInitialized) return true;

            try
            {
                DebugHelper.LogInfo("Initializing video renderer...");
                
                // تجزیه و تحلیل ویدیو
                _mediaInfo = await FFProbe.AnalyseAsync(_videoPath);
                
                if (_mediaInfo?.VideoStreams?.Count == 0)
                {
                    DebugHelper.LogError("No video streams found in the file");
                    return false;
                }

                var videoStream = _mediaInfo.PrimaryVideoStream;
                DebugHelper.LogVideoInfo($"Video Analysis:");
                DebugHelper.LogVideoInfo($"  Duration: {_mediaInfo.Duration}");
                DebugHelper.LogVideoInfo($"  Codec: {videoStream.CodecName}");
                DebugHelper.LogVideoInfo($"  Resolution: {videoStream.Width}x{videoStream.Height}");
                DebugHelper.LogVideoInfo($"  Frame Rate: {videoStream.FrameRate}");
                DebugHelper.LogVideoInfo($"  Bit Rate: {videoStream.BitRate}");

                _isInitialized = true;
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
            var frameRate = _mediaInfo.PrimaryVideoStream.FrameRate;
            var frameInterval = TimeSpan.FromSeconds(1.0 / frameRate);
            var currentPosition = startPosition;
            var tempDirectory = Path.Combine(Path.GetTempPath(), "VidLingo_Frames");

            try
            {
                // ایجاد پوشه موقت
                if (!Directory.Exists(tempDirectory))
                    Directory.CreateDirectory(tempDirectory);

                while (!cancellationToken.IsCancellationRequested && currentPosition < _mediaInfo.Duration)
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
            var frameFileName = $"frame_{position.Ticks}.jpg";
            var framePath = Path.Combine(tempDirectory, frameFileName);

            try
            {
                // تشخیص کدک و دریافت تنظیمات بهینه
                var codec = CodecManager.DetectVideoCodec(_videoPath);
                var optimizationSettings = CodecManager.GetOptimizationSettings(codec);

                // استفاده از FFMpeg.SnapshotAsync با اسکیل بهینه
                var scaleSize = ParseScale(optimizationSettings.Scale);
                
                await FFMpeg.SnapshotAsync(_videoPath, framePath, scaleSize, position);

                if (File.Exists(framePath))
                {
                    var frameData = await File.ReadAllBytesAsync(framePath, cancellationToken);
                    return new VideoFrame
                    {
                        Position = position,
                        ImageData = frameData,
                        FilePath = framePath
                    };
                }
            }
            catch (Exception ex)
            {
                DebugHelper.LogWarning($"Error extracting frame at {position}: {ex.Message}");
            }

            return null;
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

        public async Task<BitmapImage?> GetFrameAsync(TimeSpan targetPosition, CancellationToken cancellationToken = default)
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
                    var bitmapImage = new BitmapImage();
                    using var stream = new MemoryStream(closestFrame.ImageData);
                    using var randomAccessStream = stream.AsRandomAccessStream();
                    await bitmapImage.SetSourceAsync(randomAccessStream);
                    return bitmapImage;
                }
                catch (Exception ex)
                {
                    DebugHelper.LogError($"Error creating BitmapImage: {ex.Message}", ex);
                }
                finally
                {
                    closestFrame.Dispose();
                }
            }

            return null;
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
