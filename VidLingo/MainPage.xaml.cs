using Microsoft.Maui.Controls;
using System;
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
            Logger.LogInfo("MainPage constructor started");
            
            InitializeComponent();
            Logger.LogInfo("MainPage InitializeComponent completed");
            
            BindingContext = this;
            Logger.LogInfo("BindingContext set");
            
            // Event handlers for video player
            videoPlayer.VideoLoaded += OnVideoLoaded;
            videoPlayer.ErrorOccurred += OnVideoError;
            videoPlayer.PlaybackStarted += OnPlaybackStarted;
            videoPlayer.PlaybackPaused += OnPlaybackPaused;
            videoPlayer.PlaybackStopped += OnPlaybackStopped;
            videoPlayer.PlaybackEnded += OnPlaybackEnded;
            videoPlayer.DurationChanged += OnDurationChanged;
            Logger.LogInfo("Video player event handlers registered");
            
            DebugHelper.LogVideoInfo("MainPage initialized with SimpleVideoPlayer");
            
            // Load test video if available
            _ = Task.Run(LoadTestVideoAsync);
            Logger.LogInfo("MainPage constructor completed successfully");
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
            StatusLabel.Text = "ویدیو با موفقیت بارگذاری شد";
            VideoAnalyzer.LogMediaElementState("Video Loaded", videoPlayer);
        });
        DebugHelper.LogVideoInfo("Video loaded successfully");
    }

    private void OnVideoError(object? sender, string error)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = $"خطا: {error}";
            VideoAnalyzer.LogMediaElementState("Video Error", videoPlayer);
        });
        Logger.LogError($"Video playback error: {error}");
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
        });
        
        // Check for black screen after a short delay
        _ = Task.Run(async () =>
        {
            await Task.Delay(3000); // Wait 3 seconds for video to stabilize
            VideoAnalyzer.LogMediaElementState("Playback Check", videoPlayer);
            
            // If video dimensions are still 0x0 after 3 seconds, suggest solutions
            if (videoPlayer.Width <= 0 || videoPlayer.Height <= 0)
            {
                VideoAnalyzer.SuggestBlackScreenSolutions();
            }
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
                VideoAnalyzer.AnalyzeVideoFile(result.FullPath);
                
                DebugHelper.LogVideoInfo($"Video selected: {result.FullPath}");
                VideoUrl = result.FullPath;
                StatusLabel.Text = $"ویدیو بارگذاری شد: {result.FileName}";
                
                // Log the media element state after setting source
                await Task.Delay(1000); // Give it time to load
                VideoAnalyzer.LogMediaElementState("After Video Selection", videoPlayer);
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
}
