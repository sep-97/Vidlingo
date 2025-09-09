using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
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
        BindingContext = this;
        
        // Event handlers for high performance player
        highPerfVideoPlayer.VideoLoaded += OnVideoLoaded;
        highPerfVideoPlayer.ErrorOccurred += OnVideoError;
        highPerfVideoPlayer.PlaybackStarted += OnPlaybackStarted;
        highPerfVideoPlayer.PlaybackPaused += OnPlaybackPaused;
        highPerfVideoPlayer.PlaybackStopped += OnPlaybackStopped;
        
        DebugHelper.LogVideoInfo("MainPage initialized with HighPerformanceVideoPlayer");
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
}
