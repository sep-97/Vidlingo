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
        InitializeComponent();
        BindingContext = this;
        
        // Event handlers for video player
        videoPlayer.VideoLoaded += OnVideoLoaded;
        videoPlayer.ErrorOccurred += OnVideoError;
        videoPlayer.PlaybackStarted += OnPlaybackStarted;
        videoPlayer.PlaybackPaused += OnPlaybackPaused;
        videoPlayer.PlaybackStopped += OnPlaybackStopped;
        videoPlayer.PlaybackEnded += OnPlaybackEnded;
        videoPlayer.DurationChanged += OnDurationChanged;
        
        DebugHelper.LogVideoInfo("MainPage initialized with SimpleVideoPlayer");
        
        // Load test video if available
        _ = Task.Run(LoadTestVideoAsync);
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
        StatusLabel.Text = "ویدیو با موفقیت بارگذاری شد";
        DebugHelper.LogVideoInfo("Video loaded successfully");
    }

    private void OnVideoError(object? sender, string error)
    {
        StatusLabel.Text = $"خطا: {error}";
        DebugHelper.LogError($"Video error: {error}");
    }

    private void OnPlaybackStarted(object? sender, EventArgs e)
    {
        _isPlaying = true;
        PlayPauseButton.Text = "⏸️ مکث";
        PlayPauseButton.BackgroundColor = Colors.Orange;
        StatusLabel.Text = "در حال پخش...";
    }

    private void OnPlaybackPaused(object? sender, EventArgs e)
    {
        _isPlaying = false;
        PlayPauseButton.Text = "▶️ پخش";
        PlayPauseButton.BackgroundColor = Colors.Green;
        StatusLabel.Text = "متوقف شده";
    }

    private void OnPlaybackStopped(object? sender, EventArgs e)
    {
        _isPlaying = false;
        PlayPauseButton.Text = "▶️ پخش";
        PlayPauseButton.BackgroundColor = Colors.Green;
        StatusLabel.Text = "توقف";
        Position = 0;
    }

    private void OnPlaybackEnded(object? sender, EventArgs e)
    {
        _isPlaying = false;
        PlayPauseButton.Text = "▶️ پخش";
        PlayPauseButton.BackgroundColor = Colors.Green;
        StatusLabel.Text = "پایان ویدیو";
        Position = 0;
    }

    private void OnDurationChanged(object? sender, TimeSpan duration)
    {
        DurationLabel.Text = $"مدت: {duration:mm\\:ss}";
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
                DebugHelper.LogVideoInfo($"Video selected: {result.FullPath}");
                VideoUrl = result.FullPath;
                StatusLabel.Text = $"ویدیو بارگذاری شد: {result.FileName}";
            }
            else
            {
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
