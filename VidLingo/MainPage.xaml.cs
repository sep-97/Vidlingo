using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.IO;
using FFMpegCore;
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

    public string VideoUrl
    {
        get => (string)GetValue(VideoUrlProperty);
        set => SetValue(VideoUrlProperty, value);
    }

    public MainPage()
    {
        InitializeComponent();
        InitializeFFmpeg();
        BindingContext = this;
        
        // Event handlers for high performance player
        highPerfVideoPlayer.VideoLoaded += OnVideoLoaded;
        highPerfVideoPlayer.ErrorOccurred += OnVideoError;
        highPerfVideoPlayer.PlaybackStarted += OnPlaybackStarted;
        highPerfVideoPlayer.PlaybackPaused += OnPlaybackPaused;
        highPerfVideoPlayer.PlaybackStopped += OnPlaybackStopped;
        
        DebugHelper.LogVideoInfo("MainPage initialized with HighPerformanceVideoPlayer");
        
        // برای تست - بارگذاری یک ویدیو نمونه اگر وجود داشته باشد
        _ = Task.Run(LoadTestVideoAsync);
    }

    private void InitializeFFmpeg()
    {
        var ffmpegPath = Path.Combine(AppContext.BaseDirectory, "FFmpeg");
        GlobalFFOptions.Configure(new FFOptions { BinaryFolder = ffmpegPath });
    }

    private async Task LoadTestVideoAsync()
    {
        try
        {
            // چندین مسیر ممکن برای ویدیو تست
            var testVideoPaths = new[]
            {
                @"C:\Windows\Web\Screen\img103.jpg", // تصویر تست ویندوز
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
                        highPerfVideoPlayer.VideoSource = path;
                        statusLabel.Text = $"ویدیو تست بارگذاری شد: {Path.GetFileName(path)}";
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
        statusLabel.Text = "ویدیو با موفقیت بارگذاری شد";
        DebugHelper.LogVideoInfo("Video loaded successfully in HighPerformanceVideoPlayer");
    }

    private void OnVideoError(object? sender, string error)
    {
        statusLabel.Text = $"خطا: {error}";
        DebugHelper.LogError($"Video error: {error}");
    }

    private void OnPlaybackStarted(object? sender, EventArgs e)
    {
        statusLabel.Text = "پخش شروع شد";
    }

    private void OnPlaybackPaused(object? sender, EventArgs e)
    {
        statusLabel.Text = "پخش متوقف شد";
    }

    private void OnPlaybackStopped(object? sender, EventArgs e)
    {
        statusLabel.Text = "پخش خاتمه یافت";
    }

    private async void OnPickVideoClicked(object? sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "انتخاب فایل ویدیو",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, new[] { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm", ".m4v", ".3gp", ".ogv" } }
                })
            });

            if (result != null)
            {
                DebugHelper.LogVideoInfo($"Video selected: {result.FullPath}");
                VideoUrl = result.FullPath;
                
                // تشخیص کدک و نمایش اطلاعات
                var codec = CodecManager.DetectVideoCodec(result.FullPath);
                var codecDescription = CodecManager.GetCodecDescription(codec);
                
                // Set video source
                highPerfVideoPlayer.VideoSource = result.FullPath;
                statusLabel.Text = $"ویدیو بارگذاری شد: {result.FileName} - کدک: {codecDescription}";
                DebugHelper.LogVideoInfo($"HighPerformanceVideoPlayer VideoSource set to: {result.FullPath}");
                
                await DisplayAlert("ویدیو انتخاب شد", $"فایل: {result.FileName}\nکدک: {codecDescription}", "تایید");
            }
            else
            {
                DebugHelper.LogWarning("No video selected");
                statusLabel.Text = "هیچ ویدیویی انتخاب نشد";
            }
        }
        catch (Exception ex)
        {
            DebugHelper.LogError($"Error picking video: {ex.Message}", ex);
            await DisplayAlert("خطا", $"خطا در انتخاب ویدیو: {ex.Message}", "تایید");
        }
    }

    private async void OnSelectVideoClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "انتخاب فایل ویدیو",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, new[] { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm", ".m4v", ".3gp", ".ogv" } }
                })
            });

            if (result != null)
            {
                DebugHelper.LogVideoInfo($"Video selected: {result.FullPath}");
                VideoUrl = result.FullPath;
                
                // تشخیص کدک و نمایش اطلاعات
                var codec = CodecManager.DetectVideoCodec(result.FullPath);
                var codecDescription = CodecManager.GetCodecDescription(codec);
                
                // Set video source
                highPerfVideoPlayer.VideoSource = result.FullPath;
                statusLabel.Text = $"ویدیو بارگذاری شد: {result.FileName} - کدک: {codecDescription}";
                DebugHelper.LogVideoInfo($"HighPerformanceVideoPlayer VideoSource set to: {result.FullPath}");
                
                // Set source for the player
                VideoSource = result.FullPath;
                VideoPlayer.Source = result.FullPath;

                _videoRenderer = new OptimizedVideoRenderer(result.FullPath);
                var initialized = await _videoRenderer.InitializeAsync();

                if (!initialized)
                {
                    await DisplayAlert("Error", "Failed to initialize video renderer. Please check the video file and FFmpeg configuration.", "OK");
                    return;
                }

                _isPlaying = true;
                PlayPauseButton.Text = "Pause";

                await DisplayAlert("ویدیو انتخاب شد", $"فایل: {result.FileName}\nکدک: {codecDescription}", "تایید");
            }
            else
            {
                DebugHelper.LogWarning("No video selected");
                statusLabel.Text = "هیچ ویدیویی انتخاب نشد";
            }
        }
        catch (Exception ex)
        {
            DebugHelper.LogError($"Error picking video: {ex.Message}", ex);
            await DisplayAlert("خطا", $"خطا در انتخاب ویدیو: {ex.Message}", "تایید");
        }
    }
}
