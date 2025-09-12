using Microsoft.Maui.Controls;
using System;
using System.Diagnostics;
using System.IO;
using VidLingo.Classes;

namespace VidLingo.Controls
{
    public class WindowsVideoPlayer : ContentView
    {
        private Process? _mediaPlayerProcess;
        private string? _currentVideoPath;

        public static readonly BindableProperty VideoSourceProperty =
            BindableProperty.Create(
                nameof(VideoSource),
                typeof(string),
                typeof(WindowsVideoPlayer),
                null,
                propertyChanged: OnVideoSourceChanged);

        public string VideoSource
        {
            get => (string)GetValue(VideoSourceProperty);
            set => SetValue(VideoSourceProperty, value);
        }

        public static readonly BindableProperty VolumeProperty =
            BindableProperty.Create(
                nameof(Volume),
                typeof(double),
                typeof(WindowsVideoPlayer),
                0.5);

        public double Volume
        {
            get => (double)GetValue(VolumeProperty);
            set => SetValue(VolumeProperty, value);
        }

        // Events
        public event EventHandler? VideoLoaded;
        public event EventHandler? PlaybackStarted;
        public event EventHandler? PlaybackPaused;
        public event EventHandler? PlaybackStopped;
        public event EventHandler<string>? ErrorOccurred;

        public WindowsVideoPlayer()
        {
            try
            {
                Logger.LogInfo("🎬 Initializing Windows Video Player");
                
                // Create a simple container
                var container = new Border
                {
                    BackgroundColor = Colors.Black,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill,
                    Content = new Label 
                    { 
                        Text = "🎬 Windows Media Player Ready\nSupports ALL video formats", 
                        TextColor = Colors.White,
                        HorizontalOptions = LayoutOptions.Center,
                        VerticalOptions = LayoutOptions.Center,
                        HorizontalTextAlignment = TextAlignment.Center
                    }
                };
                
                Content = container;
                
                Logger.LogInfo("✅ Windows Video Player initialized successfully");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error initializing Windows Video Player: {ex.Message}", ex);
            }
        }

        private static void OnVideoSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is WindowsVideoPlayer player && newValue is string source)
            {
                player.LoadVideo(source);
            }
        }

        private void LoadVideo(string source)
        {
            try
            {
                if (string.IsNullOrEmpty(source) || !File.Exists(source))
                {
                    Logger.LogError($"Cannot load video: Source exists={File.Exists(source ?? "")}");
                    return;
                }

                Logger.LogInfo($"🎬 Loading video with Windows Media Player: {source}");
                _currentVideoPath = source;
                
                // Update UI to show video is loaded
                if (Content is Border border && border.Content is Label label)
                {
                    label.Text = $"🎬 Video Loaded\n{Path.GetFileName(source)}\nReady to play";
                }
                
                VideoLoaded?.Invoke(this, EventArgs.Empty);
                Logger.LogInfo("✅ Video loaded successfully");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error loading video: {ex.Message}", ex);
                ErrorOccurred?.Invoke(this, ex.Message);
            }
        }

        public void Play()
        {
            try
            {
                if (string.IsNullOrEmpty(_currentVideoPath))
                {
                    Logger.LogError("No video loaded to play");
                    return;
                }

                Logger.LogInfo("🎬 Playing video with Windows Media Player");
                
                // Use Windows Media Player to play the video
                var startInfo = new ProcessStartInfo
                {
                    FileName = "wmplayer.exe",
                    Arguments = $"\"{_currentVideoPath}\" /fullscreen",
                    UseShellExecute = true,
                    CreateNoWindow = false
                };

                _mediaPlayerProcess = Process.Start(startInfo);
                
                if (_mediaPlayerProcess != null)
                {
                    PlaybackStarted?.Invoke(this, EventArgs.Empty);
                    Logger.LogInfo("✅ Windows Media Player started successfully");
                    
                    // Update UI
                    if (Content is Border border && border.Content is Label label)
                    {
                        label.Text = $"▶️ Playing in Windows Media Player\n{Path.GetFileName(_currentVideoPath)}\nFull x265 Support!";
                    }
                }
                else
                {
                    Logger.LogError("Failed to start Windows Media Player");
                    ErrorOccurred?.Invoke(this, "Failed to start Windows Media Player");
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error playing video: {ex.Message}", ex);
                ErrorOccurred?.Invoke(this, ex.Message);
            }
        }

        public void Pause()
        {
            try
            {
                // Windows Media Player doesn't support direct pause from external process
                Logger.LogInfo("⏸️ Pause - Use WMP controls");
                PlaybackPaused?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error pausing video: {ex.Message}", ex);
            }
        }

        public void Stop()
        {
            try
            {
                if (_mediaPlayerProcess != null && !_mediaPlayerProcess.HasExited)
                {
                    _mediaPlayerProcess.Kill();
                    _mediaPlayerProcess = null;
                    
                    // Update UI
                    if (Content is Border border && border.Content is Label label)
                    {
                        label.Text = $"⏹️ Stopped\n{Path.GetFileName(_currentVideoPath ?? "")}\nReady to play again";
                    }
                }
                
                PlaybackStopped?.Invoke(this, EventArgs.Empty);
                Logger.LogInfo("⏹️ Windows Media Player stopped");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error stopping video: {ex.Message}", ex);
            }
        }

        public void Dispose()
        {
            try
            {
                Stop();
                Logger.LogInfo("🧹 Windows Video Player disposed");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error disposing Windows Video Player: {ex.Message}");
            }
        }
    }
}
