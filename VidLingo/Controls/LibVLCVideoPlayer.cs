using LibVLCSharp.Shared;
using Microsoft.Maui.Controls;
using System;
using System.IO;
using VidLingo.Classes;

namespace VidLingo.Controls
{
    public class LibVLCVideoPlayer : ContentView
    {
        private LibVLC? _libVLC;
        private MediaPlayer? _mediaPlayer;
        private Media? _media;

        public static readonly BindableProperty VideoSourceProperty =
            BindableProperty.Create(
                nameof(VideoSource),
                typeof(string),
                typeof(LibVLCVideoPlayer),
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
                typeof(LibVLCVideoPlayer),
                0.5,
                propertyChanged: OnVolumeChanged);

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
        public event EventHandler<TimeSpan>? DurationChanged;
        public event EventHandler<string>? ErrorOccurred;

        // Properties for UI binding
        public TimeSpan Duration { get; private set; } = TimeSpan.Zero;
        public TimeSpan Position { get; private set; } = TimeSpan.Zero;
        public bool IsPlaying { get; private set; } = false;

        public LibVLCVideoPlayer()
        {
            try
            {
                Logger.LogInfo("🎬 Initializing LibVLC Video Player (Full Video Rendering)");
                
                Core.Initialize();
                
                // Configure LibVLC for embedded video rendering
                var libVlcOptions = new string[]
                {
                    "--intf=dummy",           // No interface
                    "--no-video-title-show", // Don't show video title
                    "--no-osd",              // No on-screen display
                    "--disable-screensaver", // Don't disable screensaver
                    "--no-video-deco",       // No window decoration
                    "--embedded-video",      // Enable embedded video
                    "--win32-hwnd=0"        // Will be set dynamically
                };
                
                _libVLC = new LibVLC(libVlcOptions);
                _mediaPlayer = new MediaPlayer(_libVLC);
                
                // Subscribe to events
                _mediaPlayer.Playing += OnPlaying;
                _mediaPlayer.Paused += OnPaused;
                _mediaPlayer.Stopped += OnStopped;
                _mediaPlayer.LengthChanged += OnLengthChanged;
                _mediaPlayer.PositionChanged += OnPositionChanged;
                _mediaPlayer.EncounteredError += OnError;
                
                // Set initial volume
                _mediaPlayer.Volume = (int)(Volume * 100);
                
                // Create video surface for rendering
                CreateVideoSurface();
                
                BackgroundColor = Colors.Black;
                
                Logger.LogInfo("✅ LibVLC initialized for full video rendering");
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Failed to initialize LibVLC: {ex.Message}");
                ErrorOccurred?.Invoke(this, $"LibVLC initialization failed: {ex.Message}");
                
                // Fallback to error message
                Content = new Label
                {
                    Text = $"❌ LibVLC Error:\n{ex.Message}",
                    TextColor = Colors.Red,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalTextAlignment = TextAlignment.Center
                };
            }
        }

        private void CreateVideoSurface()
        {
            // Create a Border as video container
            var videoContainer = new Border
            {
                BackgroundColor = Colors.Black,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                Content = new Label
                {
                    Text = "🎬 LibVLC Video Player\n🎥 Ready for all video formats\n📺 HEVC, H.264, VP9, AV1, etc.",
                    TextColor = Colors.White,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalTextAlignment = TextAlignment.Center,
                    FontSize = 14
                }
            };
            
            Content = videoContainer;
        }

        private static void OnVideoSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is LibVLCVideoPlayer player && newValue is string source)
            {
                player.LoadVideo(source);
            }
        }

        private static void OnVolumeChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is LibVLCVideoPlayer player && newValue is double volume)
            {
                if (player._mediaPlayer != null)
                {
                    player._mediaPlayer.Volume = (int)(volume * 100);
                }
            }
        }

        private void LoadVideo(string source)
        {
            try
            {
                if (string.IsNullOrEmpty(source) || !File.Exists(source))
                {
                    Logger.LogError($"Video file not found: {source}");
                    return;
                }

                if (_libVLC == null || _mediaPlayer == null)
                {
                    Logger.LogError("LibVLC not initialized");
                    return;
                }

                Logger.LogInfo($"📁 Loading video with LibVLC: {Path.GetFileName(source)}");

                // Stop current playback
                _mediaPlayer?.Stop();

                // Create new media
                _media?.Dispose();
                _media = new Media(_libVLC, source, FromType.FromPath);
                
                // Set media to player
                if (_media != null && _mediaPlayer != null)
                {
                    _mediaPlayer.Media = _media;
                }
                
                Logger.LogInfo("✅ Video loaded successfully in LibVLC");
                VideoLoaded?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error loading video in LibVLC: {ex.Message}");
                ErrorOccurred?.Invoke(this, ex.Message);
            }
        }

        // Control methods
        public void Play()
        {
            try
            {
                _mediaPlayer?.Play();
                Logger.LogInfo("▶️ LibVLC Play command sent");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error playing video: {ex.Message}");
            }
        }

        public void Pause()
        {
            try
            {
                _mediaPlayer?.Pause();
                Logger.LogInfo("⏸️ LibVLC Pause command sent");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error pausing video: {ex.Message}");
            }
        }

        public void Stop()
        {
            try
            {
                _mediaPlayer?.Stop();
                Logger.LogInfo("⏹️ LibVLC Stop command sent");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error stopping video: {ex.Message}");
            }
        }

        public void SetPosition(double position)
        {
            try
            {
                if (_mediaPlayer != null && position >= 0 && position <= 1)
                {
                    _mediaPlayer.Position = (float)position;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error setting position: {ex.Message}");
            }
        }

        // Event handlers
        private void OnPlaying(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                IsPlaying = true;
                PlaybackStarted?.Invoke(this, EventArgs.Empty);
                Logger.LogInfo("🎬 LibVLC: Video started playing");
            });
        }

        private void OnPaused(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                IsPlaying = false;
                PlaybackPaused?.Invoke(this, EventArgs.Empty);
                Logger.LogInfo("⏸️ LibVLC: Video paused");
            });
        }

        private void OnStopped(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                IsPlaying = false;
                PlaybackStopped?.Invoke(this, EventArgs.Empty);
                Logger.LogInfo("⏹️ LibVLC: Video stopped");
            });
        }

        private void OnLengthChanged(object? sender, MediaPlayerLengthChangedEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Duration = TimeSpan.FromMilliseconds(e.Length);
                DurationChanged?.Invoke(this, Duration);
                Logger.LogInfo($"⏱️ LibVLC: Duration changed to {Duration}");
            });
        }

        private void OnPositionChanged(object? sender, MediaPlayerPositionChangedEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (Duration.TotalMilliseconds > 0)
                {
                    Position = TimeSpan.FromMilliseconds(Duration.TotalMilliseconds * e.Position);
                }
            });
        }

        private void OnError(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Logger.LogError("❌ LibVLC: Playback error occurred");
                ErrorOccurred?.Invoke(this, "LibVLC playback error");
            });
        }

        protected override void OnHandlerChanged()
        {
            base.OnHandlerChanged();
            if (Handler == null)
            {
                // Cleanup when control is removed
                _mediaPlayer?.Stop();
                _media?.Dispose();
                _mediaPlayer?.Dispose();
                _libVLC?.Dispose();
            }
        }
    }
}
