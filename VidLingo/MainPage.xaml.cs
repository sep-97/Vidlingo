using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;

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

    private bool _isPlaying = false;

    public MainPage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    private async void OnPickVideoClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Select a video file",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, new[] { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm" } }
                })
            });

            if (result != null)
            {
                System.Diagnostics.Debug.WriteLine($"Video selected: {result.FullPath}");
                VideoUrl = result.FullPath;
                
                // Explicitly set the VideoUrl on the MediaViewer as well
                videoPlayer.VideoUrl = result.FullPath;
                
                await DisplayAlert("Video Selected", $"Selected: {result.FileName}\nPath: {result.FullPath}", "OK");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("No video selected");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error picking video: {ex.Message}");
            await DisplayAlert("Error", $"Failed to pick video: {ex.Message}", "OK");
        }
    }

    private void OnPlayClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"Play button clicked. VideoUrl: {VideoUrl}");
            
            if (string.IsNullOrEmpty(VideoUrl))
            {
                DisplayAlert("No Video", "Please select a video file first", "OK");
                return;
            }

            System.Diagnostics.Debug.WriteLine("Calling videoPlayer.Play()");
            videoPlayer.Play();
            _isPlaying = true;
            
            System.Diagnostics.Debug.WriteLine("Play method called successfully");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in OnPlayClicked: {ex.Message}");
            DisplayAlert("Playback Error", $"Failed to play video: {ex.Message}", "OK");
        }
    }

    private void OnPauseClicked(object sender, EventArgs e)
    {
        try
        {
            videoPlayer.Pause();
            _isPlaying = false;
        }
        catch (Exception ex)
        {
            DisplayAlert("Pause Error", $"Failed to pause video: {ex.Message}", "OK");
        }
    }

    private void OnStopClicked(object sender, EventArgs e)
    {
        try
        {
            videoPlayer.Stop();
            _isPlaying = false;
        }
        catch (Exception ex)
        {
            DisplayAlert("Stop Error", $"Failed to stop video: {ex.Message}", "OK");
        }
    }

}
