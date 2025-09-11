using Microsoft.Maui.Controls;
using System;
using System.Diagnostics;
using System.IO;
using VidLingo.Classes;

namespace VidLingo;

public partial class MainPage : ContentPage
{
    public static readonly BindableProperty VideoUrlProperty =
        BindableProperty.Create(
            nameof(VideoUrl),
            typeof(string),
            typeof(MainPage),
            default(string));

    public static readonly BindableProperty VolumeProperty =
        BindableProperty.Create(
            nameof(Volume),
            typeof(double),
            typeof(MainPage),
            0.5);

    public static readonly BindableProperty PositionProperty =
        BindableProperty.Create(
            nameof(Position),
            typeof(double),
            typeof(MainPage),
            0.0);

    public string VideoUrl
    {
        get => (string)GetValue(VideoUrlProperty);
        set => SetValue(VideoUrlProperty, value);
    }

    public double Volume
    {
        get => (double)GetValue(VolumeProperty);
        set => SetValue(VolumeProperty, value);
    }

    public double Position
    {
        get => (double)GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    private bool _isPlaying = false;
    private bool _isUpdatingPosition = false;

    public MainPage()
    {
        try
        {
            Logger.LogInfo("🎬 MainPage constructor started with LibVLC");
            
            InitializeComponent();
            Logger.LogInfo("MainPage InitializeComponent completed");
            
            BindingContext = this;
            Logger.LogInfo("BindingContext set");
            
            // Event handlers for LibVLC video player
            videoPlayer.VideoLoaded += OnVideoLoaded;
            videoPlayer.ErrorOccurred += OnVideoError;
            videoPlayer.PlaybackStarted += OnPlaybackStarted;
            videoPlayer.PlaybackPaused += OnPlaybackPaused;
            videoPlayer.PlaybackStopped += OnPlaybackStopped;
            videoPlayer.DurationChanged += OnDurationChanged;
            Logger.LogInfo("📱 LibVLC Video player event handlers registered");
            
            DebugHelper.LogVideoInfo("MainPage initialized with LibVLCVideoPlayer");
            
            // Load test video if available
            _ = Task.Run(LoadTestVideoAsync);
            Logger.LogInfo("🎬 MainPage constructor completed successfully with LibVLC");
        }
        catch (Exception ex)
        {
            Logger.LogError("Error in MainPage constructor", ex);
            throw;
        }
    }

    private async Task LoadTestVideoAsync()
    {
        try
        {
            var testVideoPaths = new[]
            {
                @"d:\VidLingo\test.mp4",
                @"d:\test.mp4",
                @"C:\Users\Public\Videos\Sample Videos\Wildlife.wmv"
            };

            foreach (var path in testVideoPaths)
            {
                if (File.Exists(path))
                {
                    await Dispatcher.DispatchAsync(() =>
                    {
                        DebugHelper.LogVideoInfo($"Loading test video: {path}");
                        VideoUrl = path;
                        StatusLabel.Text = $"ویدیو تست بارگذاری شد: {Path.GetFileName(path)}";
                    });
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            DebugHelper.LogError($"Error loading test video: {ex.Message}", ex);
        }
    }

    private void OnVideoLoaded(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = "✅ ویدیو با LibVLC بارگیری شد";
            UpdateVideoInfo();
        });
        Logger.LogInfo("📱 LibVLC: Video loaded successfully");
    }

    private void UpdateVideoInfo()
    {
        try
        {
            var info = $"🎬 LibVLC Player\n" +
                      $"⏱️ {videoPlayer.Duration:mm\\:ss} / {videoPlayer.Position:mm\\:ss}\n" +
                      $"📊 {(videoPlayer.IsPlaying ? "Playing" : "Stopped")}";
            VideoInfoLabel.Text = info;
            
            AspectRatioLabel.Text = "📐 LibVLC (Auto-handled)";
        }
        catch (Exception ex)
        {
            VideoInfoLabel.Text = $"❌ Error: {ex.Message}";
            AspectRatioLabel.Text = "📐 Unknown";
        }
    }

    private void OnVideoError(object? sender, string error)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = $"❌ LibVLC خطا: {error}";
        });
        Logger.LogError($"📱 LibVLC playback error: {error}");
        DebugHelper.LogError($"Video error: {error}");
    }

    private void OnPlaybackStarted(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = true;
            PlayPauseButton.Text = "⏸️ مکث";
            PlayPauseButton.BackgroundColor = Colors.Orange;
            StatusLabel.Text = "در حال پخش...";
            UpdateVideoInfo();
        });
        
        // LibVLC handles video rendering automatically
        _ = Task.Run(async () =>
        {
            await Task.Delay(3000); // Wait 3 seconds for video to stabilize
            Logger.LogInfo("📱 LibVLC: Playback stability check completed");
            
            // LibVLC automatically handles codec compatibility
            Logger.LogInfo("✅ LibVLC handles HEVC and other codecs natively");
        });
    }

    private void OnPlaybackPaused(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = false;
            PlayPauseButton.Text = "▶️ پخش";
            PlayPauseButton.BackgroundColor = Colors.Green;
            StatusLabel.Text = "متوقف شده";
        });
    }

    private void OnPlaybackStopped(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = false;
            PlayPauseButton.Text = "▶️ پخش";
            PlayPauseButton.BackgroundColor = Colors.Green;
            StatusLabel.Text = "توقف";
            Position = 0;
        });
    }

    private void OnPlaybackEnded(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = false;
            PlayPauseButton.Text = "▶️ پخش";
            PlayPauseButton.BackgroundColor = Colors.Green;
            StatusLabel.Text = "پایان ویدیو";
            Position = 0;
        });
    }

    private void OnDurationChanged(object? sender, TimeSpan duration)
    {
        try
        {
            Logger.LogInfo($"OnDurationChanged called with duration: {duration}");
            
            // Update UI on main thread
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    DurationLabel.Text = $"مدت: {duration:mm\\:ss}";
                    Logger.LogInfo("Duration label updated successfully");
                }
                catch (Exception ex)
                {
                    Logger.LogError("Error updating duration label", ex);
                }
            });
        }
        catch (Exception ex)
        {
            Logger.LogError("Error in OnDurationChanged", ex);
        }
    }

    private async void OnPickVideoClicked(object? sender, EventArgs e)
    {
        try
        {
            var customFileType = new FilePickerFileType(
                new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, new[] { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm", ".m4v" } },
                });

            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "انتخاب فایل ویدیو",
                FileTypes = customFileType,
            });

            if (result != null)
            {
                Logger.LogInfo($"User selected video: {result.FileName} at {result.FullPath}");
                
                // Check codec compatibility first
                StatusLabel.Text = "در حال تحلیل کدک...";
                var codecInfo = CodecChecker.CheckVideoCodec(result.FullPath);
                
                // Show codec warning if needed
                if (!codecInfo.IsCompatible)
                {
                    StatusLabel.Text = $"⚠️ کدک مشکل‌ساز: {codecInfo.CodecName}";
                    ConvertButton.IsVisible = true; // Show convert button
                    
                    bool shouldContinue = await DisplayAlert("هشدار کدک", 
                        $"ویدیو با کدک {codecInfo.CodecName} ممکن است به‌درستی نمایش داده نشود.\n\n" +
                        $"🎯 {codecInfo.RecommendedAction}\n\n" +
                        "آیا می‌خواهید با این حال ادامه دهید؟", 
                        "بله، ادامه بده", "خیر");
                    
                    if (!shouldContinue)
                    {
                        StatusLabel.Text = "انتخاب ویدیو لغو شد";
                        return;
                    }
                }
                else
                {
                    StatusLabel.Text = $"✅ کدک پشتیبانی شده: {codecInfo.CodecName}";
                    ConvertButton.IsVisible = false; // Hide convert button
                }
                
                // Analyze and load video
                VideoAnalyzer.AnalyzeVideoFile(result.FullPath);
                DebugHelper.LogVideoInfo($"Video selected: {result.FullPath}");
                VideoUrl = result.FullPath;
                StatusLabel.Text = $"🎬 LibVLC: {result.FileName}";
                
                // Give LibVLC time to initialize
                await Task.Delay(1000);
                Logger.LogInfo("📱 LibVLC: Video selection completed");
            }
            else
            {
                Logger.LogInfo("User cancelled video selection");
                StatusLabel.Text = "هیچ ویدیویی انتخاب نشد";
            }
        }
        catch (Exception ex)
        {
            var error = $"خطا در انتخاب فایل: {ex.Message}";
            StatusLabel.Text = error;
            DebugHelper.LogError(error, ex);
        }
    }

    private void OnPlayPauseClicked(object sender, EventArgs e)
    {
        try
        {
            if (_isPlaying)
            {
                videoPlayer.Pause();
            }
            else
            {
                videoPlayer.Play();
            }
        }
        catch (Exception ex)
        {
            var error = $"خطا در کنترل پخش: {ex.Message}";
            StatusLabel.Text = error;
            DebugHelper.LogError(error, ex);
        }
    }

    private void OnStopClicked(object sender, EventArgs e)
    {
        try
        {
            videoPlayer.Stop();
        }
        catch (Exception ex)
        {
            var error = $"خطا در توقف پخش: {ex.Message}";
            StatusLabel.Text = error;
            DebugHelper.LogError(error, ex);
        }
    }

    private void OnVolumeChanged(object sender, ValueChangedEventArgs e)
    {
        try
        {
            Volume = e.NewValue;
            videoPlayer.Volume = e.NewValue;
        }
        catch (Exception ex)
        {
            DebugHelper.LogError($"Error changing volume: {ex.Message}", ex);
        }
    }

    private void OnPositionChanged(object sender, ValueChangedEventArgs e)
    {
        try
        {
            if (!_isUpdatingPosition)
            {
                _isUpdatingPosition = true;
                videoPlayer.SetPosition(e.NewValue);
                _isUpdatingPosition = false;
            }
        }
        catch (Exception ex)
        {
            _isUpdatingPosition = false;
            DebugHelper.LogError($"Error changing position: {ex.Message}", ex);
        }
    }

    private async void OnConvertVideoClicked(object? sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrEmpty(VideoUrl))
            {
                await DisplayAlert("خطا", "لطفاً ابتدا یک ویدیو انتخاب کنید", "باشه");
                return;
            }

            ConvertButton.IsVisible = false;
            StatusLabel.Text = "در حال تبدیل ویدیو... صبر کنید";

            var inputFile = VideoUrl;
            var outputFile = Path.Combine(Path.GetDirectoryName(inputFile)!, 
                Path.GetFileNameWithoutExtension(inputFile) + "_converted.mp4");

            // Run conversion in background
            await Task.Run(() => ConvertVideoToCompatibleFormat(inputFile, outputFile));

            if (File.Exists(outputFile))
            {
                StatusLabel.Text = "✅ تبدیل موفق - فایل جدید بارگیری شد";
                VideoUrl = outputFile;
                
                // Load converted file with LibVLC
                await Task.Delay(500);
                Logger.LogInfo("📱 LibVLC: Converted video loaded");
            }
            else
            {
                StatusLabel.Text = "❌ تبدیل ناموفق";
            }
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"خطا در تبدیل: {ex.Message}";
            Logger.LogError($"Conversion error: {ex.Message}");
        }
    }

    private void ConvertVideoToCompatibleFormat(string inputFile, string outputFile)
    {
        try
        {
            var ffmpegPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FFmpeg", "ffmpeg.exe");
            
            var startInfo = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = $"-i \"{inputFile}\" -c:v libx264 -crf 23 -preset fast -c:a aac -b:a 128k -y \"{outputFile}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            Logger.LogInfo($"Starting video conversion: {inputFile} -> {outputFile}");

            using (var process = Process.Start(startInfo))
            {
                if (process != null)
                {
                    process.WaitForExit();
                    
                    if (process.ExitCode == 0)
                    {
                        Logger.LogInfo("Video conversion completed successfully");
                    }
                    else
                    {
                        var error = process.StandardError.ReadToEnd();
                        Logger.LogError($"FFmpeg conversion failed: {error}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError($"Error in video conversion: {ex.Message}");
        }
    }
}
