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
    private bool _isUsingLibVLC = false; // Track which player is active

    public MainPage()
    {
        try
        {
            Logger.LogInfo("🎬 MainPage constructor started with Smart Codec Detection");
            
            InitializeComponent();
            Logger.LogInfo("MainPage InitializeComponent completed");
            
            BindingContext = this;
            Logger.LogInfo("BindingContext set");
            
            // Event handlers for SimpleVideoPlayer (MediaElement based)
            videoPlayer.VideoLoaded += OnVideoLoaded;
            videoPlayer.ErrorOccurred += OnVideoError;
            videoPlayer.PlaybackStarted += OnPlaybackStarted;
            videoPlayer.PlaybackPaused += OnPlaybackPaused;
            videoPlayer.PlaybackStopped += OnPlaybackStopped;
            Logger.LogInfo("🎬 SimpleVideoPlayer event handlers registered");
            
            // Event handlers for LibVLC Player
            libVLCPlayer.VideoLoaded += OnLibVLCVideoLoaded;
            libVLCPlayer.ErrorOccurred += OnLibVLCVideoError;
            libVLCPlayer.PlaybackStarted += OnLibVLCPlaybackStarted;
            libVLCPlayer.PlaybackPaused += OnLibVLCPlaybackPaused;
            libVLCPlayer.PlaybackStopped += OnLibVLCPlaybackStopped;
            Logger.LogInfo("🎬 LibVLC Player event handlers registered");
            
            // Event handlers for Windows Media Player
            windowsPlayer.VideoLoaded += OnWindowsPlayerVideoLoaded;
            windowsPlayer.ErrorOccurred += OnWindowsPlayerVideoError;
            windowsPlayer.PlaybackStarted += OnWindowsPlayerPlaybackStarted;
            windowsPlayer.PlaybackPaused += OnWindowsPlayerPlaybackPaused;
            windowsPlayer.PlaybackStopped += OnWindowsPlayerPlaybackStopped;
            Logger.LogInfo("🎬 Windows Media Player event handlers registered");
            
            DebugHelper.LogVideoInfo("MainPage initialized with Smart Codec Detection");
            
            // Log initial player visibility
            Logger.LogInfo($"🎬 Initial Player Visibility: WindowsPlayer={windowsPlayer.IsVisible}, SimplePlayer={videoPlayer.IsVisible}, LibVLC={libVLCPlayer.IsVisible}");
            
            // Don't auto-load test videos - let user select their own videos
            // _ = Task.Run(LoadTestVideoAsync);
            Logger.LogInfo("🎬 MainPage constructor completed successfully");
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
                        SelectOptimalPlayerForVideo(path, Path.GetFileName(path));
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
            StatusLabel.Text = "✅ ویدیو با SimpleVideoPlayer بارگیری شد";
            UpdateVideoInfo();
        });
        Logger.LogInfo("📱 SimpleVideoPlayer: Video loaded successfully");
    }

    private void OnVideoError(object? sender, string errorMessage)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = $"❌ خطا: {errorMessage}";
            VideoInfoLabel.Text = "❌ این فرمت ویدیو پشتیبانی نمی‌شود";
            
            // Show convert button for unsupported videos
            ConvertButton.IsVisible = true;
            
            // Show codec suggestion
            if (errorMessage.Contains("HEVC") || errorMessage.Contains("x265") || 
                errorMessage.Contains("format") || errorMessage.Contains("codec"))
            {
                AspectRatioLabel.Text = "💡 ویدیو را به MP4 H.264 تبدیل کنید";
            }
            else
            {
                AspectRatioLabel.Text = "💡 فرمت پشتیبانی نمی‌شود";
            }
        });
        Logger.LogError($"📱 SimpleVideoPlayer: {errorMessage}");
    }

    private void OnPlaybackStarted(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = true;
            StatusLabel.Text = "▶️ در حال پخش";
            UpdateVideoInfo();
        });
        Logger.LogInfo("📱 SimpleVideoPlayer: Playback started");
    }

    private void OnPlaybackPaused(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = false;
            StatusLabel.Text = "⏸️ متوقف شد";
            UpdateVideoInfo();
        });
        Logger.LogInfo("📱 SimpleVideoPlayer: Playback paused");
    }

    private void OnPlaybackStopped(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = false;
            StatusLabel.Text = "⏹️ متوقف";
            UpdateVideoInfo();
        });
        Logger.LogInfo("📱 SimpleVideoPlayer: Playback stopped");
    }

    private void UpdateVideoInfo()
    {
        try
        {
            var state = _isPlaying ? "Playing" : "Stopped";
            var info = $"🎬 SimpleVideoPlayer (MediaElement)\n" +
                      $"⏱️ {videoPlayer.Duration:mm\\:ss} / {videoPlayer.Position:mm\\:ss}\n" +
                      $"📊 {state}";
            VideoInfoLabel.Text = info;
            
            AspectRatioLabel.Text = "📐 MediaElement (MP4/H.264 Best)";
        }
        catch (Exception ex)
        {
            VideoInfoLabel.Text = $"❌ Error: {ex.Message}";
            AspectRatioLabel.Text = "📐 Unknown";
        }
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
                
                // Smart codec detection and player selection
                SelectOptimalPlayerForVideo(result.FullPath, result.FileName);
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
                if (_isUsingLibVLC)
                {
                    libVLCPlayer.Pause();
                }
                else
                {
                    videoPlayer.Pause();
                }
            }
            else
            {
                if (_isUsingLibVLC)
                {
                    libVLCPlayer.Play();
                }
                else
                {
                    videoPlayer.Play();
                }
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
            if (_isUsingLibVLC)
            {
                libVLCPlayer.Stop();
            }
            else
            {
                videoPlayer.Stop();
            }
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
            
            if (_isUsingLibVLC)
            {
                libVLCPlayer.Volume = e.NewValue;
            }
            else
            {
                videoPlayer.Volume = e.NewValue;
            }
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
                
                if (_isUsingLibVLC)
                {
                    // LibVLC uses normalized position (0.0 to 1.0)
                    if (libVLCPlayer.Duration.TotalSeconds > 0)
                    {
                        double normalizedPosition = e.NewValue / libVLCPlayer.Duration.TotalSeconds;
                        libVLCPlayer.SetPosition(normalizedPosition);
                    }
                }
                else
                {
                    videoPlayer.SeekTo(TimeSpan.FromSeconds(e.NewValue));
                }
                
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

    private async Task<string> AutoConvertVideo(string inputFile)
    {
        try
        {
            var outputFile = Path.Combine(Path.GetDirectoryName(inputFile)!, 
                Path.GetFileNameWithoutExtension(inputFile) + "_h264_converted.mp4");
            
            // Check if already converted
            if (File.Exists(outputFile))
            {
                Logger.LogInfo($"✅ Converted file already exists: {outputFile}");
                return outputFile;
            }
            
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StatusLabel.Text = "🔄 Converting HEVC 10-bit to H.264... Please wait";
            });
            
            var ffmpegPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FFmpeg", "ffmpeg.exe");
            
            // Fast conversion settings - good quality, faster speed
            var startInfo = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = $"-i \"{inputFile}\" -c:v libx264 -crf 20 -preset faster -pix_fmt yuv420p -c:a copy -y \"{outputFile}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            Logger.LogInfo($"🔄 Auto-converting: {Path.GetFileName(inputFile)} → H.264");

            using (var process = Process.Start(startInfo))
            {
                if (process != null)
                {
                    await process.WaitForExitAsync();
                    
                    if (process.ExitCode == 0 && File.Exists(outputFile))
                    {
                        Logger.LogInfo($"✅ Conversion successful: {outputFile}");
                        return outputFile;
                    }
                    else
                    {
                        var error = await process.StandardError.ReadToEndAsync();
                        Logger.LogError($"❌ FFmpeg conversion failed: {error}");
                        return string.Empty;
                    }
                }
            }
            
            return string.Empty;
        }
        catch (Exception ex)
        {
            Logger.LogError($"❌ Error in auto-conversion: {ex.Message}");
            return string.Empty;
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

    #region Smart Codec Detection and Player Selection

    private void SelectOptimalPlayerForVideo(string videoPath, string fileName)
    {
        try
        {
            StatusLabel.Text = "🔍 در حال تحلیل کدک ویدیو...";
            
            // Analyze video codec
            var codecInfo = CodecChecker.CheckVideoCodec(videoPath);
            
            Logger.LogInfo($"🔍 Codec Analysis Results:");
            Logger.LogInfo($"   - File: {fileName}");
            Logger.LogInfo($"   - Codec: {codecInfo.CodecName}");
            Logger.LogInfo($"   - Profile: {codecInfo.Profile}");
            Logger.LogInfo($"   - Pixel Format: {codecInfo.PixelFormat}");
            Logger.LogInfo($"   - Dimensions: {codecInfo.Width}x{codecInfo.Height}");
            Logger.LogInfo($"   - Compatible with MediaElement: {codecInfo.IsCompatible}");
            
            // Set video source
            VideoUrl = videoPath;
            
            // Check if it's a problematic codec like x265/HEVC 10-bit
            bool isProblematicCodec = IsProblematicCodec(codecInfo);
            
            if (isProblematicCodec)
            {
                // Auto-convert problematic codecs to H.264 (HEVC 10-bit, VP9, AV1)
                Logger.LogInfo($"⚠️ Problematic codec detected: {codecInfo.CodecName} {codecInfo.Profile}");
                Logger.LogInfo("🔄 Starting automatic conversion to H.264...");
                
                StatusLabel.Text = $"🔄 Converting {fileName} to compatible format...";
                ConvertButton.IsVisible = false;
                
                // Run conversion in background
                _ = Task.Run(async () =>
                {
                    var convertedPath = await AutoConvertVideo(videoPath);
                    
                    if (!string.IsNullOrEmpty(convertedPath) && File.Exists(convertedPath))
                    {
                        // Load the converted file
                        await MainThread.InvokeOnMainThreadAsync(() =>
                        {
                            VideoUrl = convertedPath;
                            _isUsingLibVLC = false;
                            UseMediaElementPlayer();
                            StatusLabel.Text = $"✅ Playing converted: {Path.GetFileName(convertedPath)}";
                            VideoInfoLabel.Text = $"🎬 MediaElement - H.264 (Converted from {codecInfo.CodecName})";
                            AspectRatioLabel.Text = $"📐 {codecInfo.Width}x{codecInfo.Height} | Converted to yuv420p";
                            Logger.LogInfo("✅ Playing converted H.264 file with MediaElement");
                        });
                    }
                    else
                    {
                        await MainThread.InvokeOnMainThreadAsync(() =>
                        {
                            StatusLabel.Text = "❌ Conversion failed - please try another file";
                            Logger.LogError("❌ Video conversion failed");
                        });
                    }
                });
                
                return; // Exit early for conversion
            }
            else
            {
                // Use MediaElement for compatible codecs
                _isUsingLibVLC = false;
                UseMediaElementPlayer();
                StatusLabel.Text = $"✅ MediaElement: {fileName}";
                VideoInfoLabel.Text = $"🎬 MediaElement - {codecInfo.CodecName}";
                ConvertButton.IsVisible = false;
                AspectRatioLabel.Text = $"📐 {codecInfo.Width}x{codecInfo.Height} | {codecInfo.PixelFormat}";
                Logger.LogInfo("✅ Using MediaElement Player for compatible codec");
            }
            
            // Update video info
            VideoAnalyzer.AnalyzeVideoFile(videoPath);
            DebugHelper.LogVideoInfo($"Video selected: {videoPath}");
        }
        catch (Exception ex)
        {
            Logger.LogError($"Error in SelectOptimalPlayerForVideo: {ex.Message}", ex);
            StatusLabel.Text = $"❌ خطا در تحلیل ویدیو: {ex.Message}";
        }
    }

    private bool IsProblematicCodec(VideoCodecInfo codecInfo)
    {
        // Check for x265/HEVC codecs
        if (codecInfo.CodecName?.ToLower().Contains("hevc") == true || 
            codecInfo.CodecName?.ToLower().Contains("h265") == true ||
            codecInfo.CodecName?.ToLower().Contains("x265") == true)
        {
            return true;
        }
        
        // Check for 10-bit videos
        if (codecInfo.PixelFormat?.Contains("10") == true)
        {
            return true;
        }
        
        // Check for AV1
        if (codecInfo.CodecName?.ToLower() == "av1")
        {
            return true;
        }
        
        return false;
    }

    private void UseLibVLCPlayer()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                // Hide other players
                videoPlayer.IsVisible = false;
                windowsPlayer.IsVisible = false;
                
                // Show LibVLC player
                libVLCPlayer.IsVisible = true;
                
                Logger.LogInfo("✅ Switched to LibVLC Player with VideoView and Hardware Acceleration");
                Logger.LogInfo($"🎬 Player Visibility After Switch: WindowsPlayer={windowsPlayer.IsVisible}, SimplePlayer={videoPlayer.IsVisible}, LibVLC={libVLCPlayer.IsVisible}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error switching to LibVLC Player: {ex.Message}");
                // Fallback to MediaElement
                UseMediaElementPlayer();
            }
        });
    }

    private void UseWindowsMediaPlayer()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                // Hide other players
                videoPlayer.IsVisible = false;
                libVLCPlayer.IsVisible = false;
                
                // Show Windows Media Player
                windowsPlayer.IsVisible = true;
                
                Logger.LogInfo("✅ Switched to Windows Media Player");
                Logger.LogInfo($"🎬 Player Visibility After Switch: WindowsPlayer={windowsPlayer.IsVisible}, SimplePlayer={videoPlayer.IsVisible}, LibVLC={libVLCPlayer.IsVisible}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error switching to Windows Media Player: {ex.Message}");
                // Fallback to MediaElement
                UseMediaElementPlayer();
            }
        });
    }

    private void UseMediaElementPlayer()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                // Hide other players
                windowsPlayer.IsVisible = false;
                libVLCPlayer.IsVisible = false;
                
                // Show MediaElement player
                videoPlayer.IsVisible = true;
                
                Logger.LogInfo("✅ Switched to MediaElement player");
                Logger.LogInfo($"🎬 Player Visibility After Switch: WindowsPlayer={windowsPlayer.IsVisible}, SimplePlayer={videoPlayer.IsVisible}, LibVLC={libVLCPlayer.IsVisible}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error switching to MediaElement player: {ex.Message}");
                throw;
            }
        });
    }

    private bool ShouldUseLibVLC(VideoCodecInfo codecInfo, string fileName)
    {
        // Start with MediaElement for all files, only switch to LibVLC if absolutely necessary
        
        // Only use LibVLC for severely problematic codecs
        if (codecInfo.CodecName?.ToLower() == "av1")
        {
            Logger.LogInfo("🔄 AV1 detected, using LibVLC");
            return true;
        }
        
        // For HEVC 10-bit specifically - try MediaElement first
        if (codecInfo.CodecName?.ToLower().Contains("hevc") == true || 
            codecInfo.CodecName?.ToLower().Contains("h265") == true)
        {
            if (codecInfo.PixelFormat?.Contains("10") == true)
            {
                Logger.LogInfo("ℹ️ HEVC 10-bit detected - trying MediaElement first, can switch to LibVLC if needed");
                return false; // Try MediaElement first
            }
        }
        
        return false; // Use MediaElement for everything else
    }

    private void SwitchToLibVLC(string videoPath, string fileName, VideoCodecInfo codecInfo)
    {
        try
        {
            _isUsingLibVLC = true;
            
            // Hide MediaElement player and show LibVLC player
            videoPlayer.IsVisible = false;
            libVLCPlayer.IsVisible = true;
            
            // Set video source
            VideoUrl = videoPath;
            
            StatusLabel.Text = $"🎬 LibVLC: {fileName}";
            VideoInfoLabel.Text = $"🎬 LibVLC Player - {codecInfo.CodecName}";
            AspectRatioLabel.Text = $"📐 {codecInfo.Width}x{codecInfo.Height} | {codecInfo.PixelFormat}";
            
            ConvertButton.IsVisible = false; // Hide convert button since LibVLC can handle it
            
            Logger.LogInfo("✅ Successfully switched to LibVLC Player");
        }
        catch (Exception ex)
        {
            Logger.LogError($"Error switching to LibVLC: {ex.Message}", ex);
            StatusLabel.Text = $"❌ خطا در تغییر به LibVLC: {ex.Message}";
        }
    }

    private void SwitchToMediaElement(string videoPath, string fileName, VideoCodecInfo codecInfo)
    {
        try
        {
            _isUsingLibVLC = false;
            
            // Hide LibVLC player and show MediaElement player
            libVLCPlayer.IsVisible = false;
            videoPlayer.IsVisible = true;
            
            // Set video source
            VideoUrl = videoPath;
            
            StatusLabel.Text = $"🎬 MediaElement: {fileName}";
            VideoInfoLabel.Text = $"🎬 MediaElement Player - {codecInfo.CodecName}";
            AspectRatioLabel.Text = $"📐 {codecInfo.Width}x{codecInfo.Height} | {codecInfo.PixelFormat}";
            
            ConvertButton.IsVisible = false; // Hide convert button for compatible videos
            
            Logger.LogInfo("✅ Successfully switched to MediaElement Player");
        }
        catch (Exception ex)
        {
            Logger.LogError($"Error switching to MediaElement: {ex.Message}", ex);
            StatusLabel.Text = $"❌ خطا در تغییر به MediaElement: {ex.Message}";
        }
    }

    #endregion

    #region LibVLC Event Handlers

    private void OnLibVLCVideoLoaded(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = "✅ ویدیو با LibVLC بارگیری شد";
            UpdateVideoInfo();
        });
        Logger.LogInfo("🎬 LibVLC: Video loaded successfully");
    }

    private void OnLibVLCVideoError(object? sender, string errorMessage)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = $"❌ خطای LibVLC: {errorMessage}";
            VideoInfoLabel.Text = "❌ خطا در بارگیری ویدیو";
            
            // Suggest MediaElement as fallback
            AspectRatioLabel.Text = "💡 در حال تلاش با MediaElement...";
            
            // Try falling back to MediaElement
            if (_isUsingLibVLC)
            {
                _ = Task.Run(async () =>
                {
                    await Task.Delay(1000);
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        libVLCPlayer.IsVisible = false;
                        videoPlayer.IsVisible = true;
                        _isUsingLibVLC = false;
                        StatusLabel.Text = "🔄 تلاش با MediaElement...";
                    });
                });
            }
        });
        Logger.LogError($"🎬 LibVLC: {errorMessage}");
    }

    private void OnLibVLCPlaybackStarted(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = true;
            StatusLabel.Text = "▶️ در حال پخش (LibVLC)";
            UpdateVideoInfo();
        });
        Logger.LogInfo("🎬 LibVLC: Playback started");
    }

    private void OnLibVLCPlaybackPaused(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = false;
            StatusLabel.Text = "⏸️ متوقف شده (LibVLC)";
        });
        Logger.LogInfo("🎬 LibVLC: Playback paused");
    }

    private void OnLibVLCPlaybackStopped(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = false;
            StatusLabel.Text = "⏹️ توقف (LibVLC)";
        });
        Logger.LogInfo("🎬 LibVLC: Playback stopped");
    }

    #endregion

    #region Windows Media Player Event Handlers

    private void OnWindowsPlayerVideoLoaded(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = "✅ ویدیو با Windows Media Player بارگیری شد";
            UpdateWindowsPlayerVideoInfo();
        });
        Logger.LogInfo("🎬 Windows Media Player: Video loaded successfully");
    }

    private void OnWindowsPlayerVideoError(object? sender, string errorMessage)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = $"❌ خطا در Windows Media Player: {errorMessage}";
            VideoInfoLabel.Text = "❌ خطا در پخش ویدیو";
            
            // Show convert button as fallback
            ConvertButton.IsVisible = true;
            AspectRatioLabel.Text = "💡 سعی کنید فایل را تبدیل کنید";
        });
        Logger.LogError($"🎬 Windows Media Player: {errorMessage}");
    }

    private void OnWindowsPlayerPlaybackStarted(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = true;
            StatusLabel.Text = "▶️ در حال پخش با Windows Media Player";
            UpdateWindowsPlayerVideoInfo();
        });
        Logger.LogInfo("🎬 Windows Media Player: Playback started");
    }

    private void OnWindowsPlayerPlaybackPaused(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = false;
            StatusLabel.Text = "⏸️ متوقف شد";
            UpdateWindowsPlayerVideoInfo();
        });
        Logger.LogInfo("🎬 Windows Media Player: Playback paused");
    }

    private void OnWindowsPlayerPlaybackStopped(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isPlaying = false;
            StatusLabel.Text = "⏹️ متوقف";
            UpdateWindowsPlayerVideoInfo();
        });
        Logger.LogInfo("🎬 Windows Media Player: Playback stopped");
    }

    private void UpdateWindowsPlayerVideoInfo()
    {
        try
        {
            var state = _isPlaying ? "Playing" : "Stopped";
            var info = $"🎬 Windows Media Player\n" +
                      $"📊 {state}\n" +
                      $"💽 Universal Codec Support";
            VideoInfoLabel.Text = info;
        }
        catch (Exception ex)
        {
            Logger.LogError($"Error updating Windows Media Player video info: {ex.Message}", ex);
        }
    }

    #endregion
}
