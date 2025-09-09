using Microsoft.Maui.Controls;
using System;
using System.IO;
using System.Threading.Tasks;
using VidLingo.Classes;

namespace VidLingo.Controls
{
    public class SimpleVideoViewer : ContentView
    {
        private Image _imageView;
        private string? _currentVideoPath;
        private bool _isPlaying = false;
        private TimeSpan _currentPosition = TimeSpan.Zero;
        private Timer? _playbackTimer;

        public static readonly BindableProperty VideoUrlProperty =
            BindableProperty.Create(
                nameof(VideoUrl),
                typeof(string),
                typeof(SimpleVideoViewer),
                default(string),
                propertyChanged: OnVideoUrlChanged);

        public string VideoUrl
        {
            get => (string)GetValue(VideoUrlProperty);
            set => SetValue(VideoUrlProperty, value);
        }

        private static void OnVideoUrlChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is SimpleVideoViewer viewer && newValue is string url)
            {
                DebugHelper.LogVideoInfo($"SimpleVideoViewer: VideoUrl changed to {url}");
                viewer._currentVideoPath = url;
                _ = viewer.LoadVideoAsync(url);
            }
        }

        public SimpleVideoViewer()
        {
            _imageView = new Image
            {
                BackgroundColor = Colors.Black,
                Aspect = Aspect.AspectFit,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };

            Content = new Grid
            {
                BackgroundColor = Colors.Black,
                Children = { _imageView }
            };

            DebugHelper.LogVideoInfo("SimpleVideoViewer created");
        }

        private string FindFFmpegPath()
        {
            // تلاش برای پیدا کردن FFmpeg در چندین مسیر ممکن
            var searchPaths = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "FFmpeg", "ffmpeg.exe"),
                Path.Combine(System.Reflection.Assembly.GetExecutingAssembly().Location, "..", "FFmpeg", "ffmpeg.exe"),
                Path.Combine(Environment.CurrentDirectory, "FFmpeg", "ffmpeg.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FFmpeg", "ffmpeg.exe"),
                "ffmpeg.exe" // در صورتی که در PATH باشد
            };

            foreach (var path in searchPaths)
            {
                try
                {
                    var normalizedPath = Path.GetFullPath(path);
                    DebugHelper.LogVideoInfo($"Checking FFmpeg path: {normalizedPath}");
                    if (File.Exists(normalizedPath))
                    {
                        DebugHelper.LogVideoInfo($"FFmpeg found at: {normalizedPath}");
                        return normalizedPath;
                    }
                }
                catch (Exception ex)
                {
                    DebugHelper.LogWarning($"Error checking path {path}: {ex.Message}");
                }
            }

            // اگر در هیچ جا پیدا نشد، سعی کن از PATH استفاده کنی
            try
            {
                var processInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "where",
                    Arguments = "ffmpeg.exe",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };

                using (var process = System.Diagnostics.Process.Start(processInfo))
                {
                    var output = process?.StandardOutput.ReadToEnd().Trim();
                    if (!string.IsNullOrEmpty(output) && File.Exists(output))
                    {
                        DebugHelper.LogVideoInfo($"FFmpeg found in PATH: {output}");
                        return output;
                    }
                }
            }
            catch (Exception ex)
            {
                DebugHelper.LogWarning($"Error searching in PATH: {ex.Message}");
            }

            DebugHelper.LogError("FFmpeg not found in any location");
            return string.Empty;
        }

        private async Task LoadVideoAsync(string videoPath)
        {
            if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath))
            {
                DebugHelper.LogError($"Video file not found: {videoPath}");
                return;
            }

            try
            {
                DebugHelper.LogVideoInfo($"Loading video: {videoPath}");
                
                // نمایش اولین فریم
                await DisplayFrameAsync(TimeSpan.Zero);
                
                DebugHelper.LogVideoInfo("Video loaded successfully");
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Failed to load video: {ex.Message}", ex);
            }
        }

        public async void Play()
        {
            if (_isPlaying || string.IsNullOrEmpty(_currentVideoPath)) return;

            DebugHelper.LogVideoInfo("Starting playback");
            _isPlaying = true;

            _playbackTimer = new Timer(async _ =>
            {
                if (!_isPlaying) return;

                try
                {
                    await DisplayFrameAsync(_currentPosition);
                    _currentPosition = _currentPosition.Add(TimeSpan.FromMilliseconds(100)); // 10 FPS
                }
                catch (Exception ex)
                {
                    DebugHelper.LogError($"Playback error: {ex.Message}");
                    Stop();
                }
            }, null, TimeSpan.Zero, TimeSpan.FromMilliseconds(100));

            await Task.CompletedTask; // To satisfy async requirement
        }

        public void Pause()
        {
            DebugHelper.LogVideoInfo("Pausing playback");
            _isPlaying = false;
            _playbackTimer?.Dispose();
        }

        public void Stop()
        {
            DebugHelper.LogVideoInfo("Stopping playback");
            _isPlaying = false;
            _playbackTimer?.Dispose();
            _currentPosition = TimeSpan.Zero;
        }

        private async Task DisplayFrameAsync(TimeSpan position)
        {
            try
            {
                var tempPath = Path.Combine(Path.GetTempPath(), $"simple_frame_{DateTime.Now.Ticks}.jpg");
                
                // استفاده از FFmpeg برای استخراج فریم
                var ffmpegPath = FindFFmpegPath();
                
                if (string.IsNullOrEmpty(ffmpegPath) || !File.Exists(ffmpegPath))
                {
                    DebugHelper.LogError($"FFmpeg not found. Searched path: {ffmpegPath}");
                    DebugHelper.LogFFmpegPath();
                    return;
                }

                var args = $"-i \"{_currentVideoPath}\" -ss {position.TotalSeconds:F2} -vframes 1 -q:v 2 -y \"{tempPath}\"";
                
                DebugHelper.LogVideoInfo($"Running FFmpeg: {ffmpegPath} {args}");
                
                var processInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = ffmpegPath,
                    Arguments = args,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                // اجرای FFmpeg در background thread
                await Task.Run(async () =>
                {
                    using (var process = System.Diagnostics.Process.Start(processInfo))
                    {
                        if (process != null)
                        {
                            await process.WaitForExitAsync();
                            
                            DebugHelper.LogVideoInfo($"FFmpeg exit code: {process.ExitCode}");
                            
                            if (process.ExitCode == 0 && File.Exists(tempPath))
                            {
                                DebugHelper.LogVideoInfo($"Frame extracted successfully: {tempPath}");
                                
                                // بازگشت به UI thread برای آپدیت تصویر
                                await MainThread.InvokeOnMainThreadAsync(() =>
                                {
                                    try
                                    {
                                        _imageView.Source = ImageSource.FromFile(tempPath);
                                        DebugHelper.LogVideoInfo("Image source updated");
                                    }
                                    catch (Exception ex)
                                    {
                                        DebugHelper.LogError($"Error updating image source: {ex.Message}");
                                    }
                                });

                                // پاک کردن فایل موقت
                                try
                                {
                                    File.Delete(tempPath);
                                }
                                catch (Exception ex)
                                {
                                    DebugHelper.LogWarning($"Could not delete temp file: {ex.Message}");
                                }
                            }
                            else
                            {
                                DebugHelper.LogError($"FFmpeg failed or output file not found. Exit code: {process.ExitCode}");
                                if (!File.Exists(tempPath))
                                {
                                    DebugHelper.LogError($"Output file does not exist: {tempPath}");
                                }
                            }
                        }
                        else
                        {
                            DebugHelper.LogError("Failed to start FFmpeg process");
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Failed to display frame: {ex.Message}", ex);
            }
        }
    }
}
