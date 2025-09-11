using LibVLCSharp.Shared;
using LibVLCSharp.MAUI;
using Microsoft.Maui.Controls;
using VidLingo.Classes;
using System;
using System.IO;

namespace VidLingo.Controls
{
    public class LibVLCNativeVideoPlayer : ContentView
    {
        private LibVLC? _libVLC;
        private MediaPlayer? _mediaPlayer;
        private VideoView? _videoView;

        public static readonly BindableProperty VideoSourceProperty =
            BindableProperty.Create(
                nameof(VideoSource),
                typeof(string),
                typeof(LibVLCNativeVideoPlayer),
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
                typeof(LibVLCNativeVideoPlayer),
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

        public LibVLCNativeVideoPlayer()
        {
            try
            {
                Logger.LogInfo("🎬 Initializing LibVLC Native Video Player with VideoView");
                
                Core.Initialize();
                
                // Create LibVLC instance
                _libVLC = new LibVLC();
                _mediaPlayer = new MediaPlayer(_libVLC);
                
                // Create VideoView for native video rendering
                _videoView = new VideoView
                {
                    MediaPlayer = _mediaPlayer,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                };
                
                // Set as content
                Content = _videoView;
                
                // Subscribe to events
                _mediaPlayer.Playing += OnPlaying;
                _mediaPlayer.Paused += OnPaused;
                _mediaPlayer.Stopped += OnStopped;
                _mediaPlayer.LengthChanged += OnLengthChanged;
                _mediaPlayer.PositionChanged += OnPositionChanged;
                _mediaPlayer.EncounteredError += OnError;
                
                // Set initial volume
                _mediaPlayer.Volume = (int)(Volume * 100);
                
                BackgroundColor = Colors.Black;
                
                Logger.LogInfo("✅ LibVLC Native Video Player initialized with VideoView");
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Failed to initialize LibVLC Native Player: {ex.Message}");
                ErrorOccurred?.Invoke(this, $"LibVLC initialization failed: {ex.Message}");
                
                // Fallback to error message
                Content = new Label
                {
                    Text = $"❌ LibVLC Native Error:\n{ex.Message}",
                    TextColor = Colors.Red,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalTextAlignment = TextAlignment.Center
                };
            }
        }

        private static void OnVideoSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is LibVLCNativeVideoPlayer player && newValue is string source)
            {
                player.LoadVideo(source);
            }
        }

        private static void OnVolumeChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is LibVLCNativeVideoPlayer player && newValue is double volume && player._mediaPlayer != null)
            {
                player._mediaPlayer.Volume = (int)(volume * 100);
            }
        }

        private void LoadVideo(string source)
        {
            try
            {
                if (_mediaPlayer == null || string.IsNullOrEmpty(source) || !File.Exists(source))
                {
                    Logger.LogError($"Cannot load video: MediaPlayer={_mediaPlayer != null}, Source exists={File.Exists(source ?? "")}");
                    return;
                }

                Logger.LogInfo($"🎬 Loading video with LibVLC Native: {source}");
                
                var media = new Media(_libVLC, source, FromType.FromPath);
                _mediaPlayer.Media = media;
                
                Logger.LogInfo("✅ Video loaded successfully with LibVLC Native VideoView");
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error loading video: {ex.Message}");
                ErrorOccurred?.Invoke(this, $"Failed to load video: {ex.Message}");
            }
        }

        public void Play()
        {
            try
            {
                if (_mediaPlayer?.Media != null)
                {
                    _mediaPlayer.Play();
                    Logger.LogInfo("🎬 LibVLC Native: Play command sent");
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error playing video: {ex.Message}");
                ErrorOccurred?.Invoke(this, $"Play failed: {ex.Message}");
            }
        }

        public void Pause()
        {
            try
            {
                _mediaPlayer?.Pause();
                Logger.LogInfo("⏸️ LibVLC Native: Pause command sent");
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error pausing video: {ex.Message}");
            }
        }

        public void Stop()
        {
            try
            {
                _mediaPlayer?.Stop();
                Logger.LogInfo("⏹️ LibVLC Native: Stop command sent");
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error stopping video: {ex.Message}");
            }
        }

        public void SetPosition(double position)
        {
            try
            {
                if (_mediaPlayer != null)
                {
                    _mediaPlayer.Position = (float)position;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error setting position: {ex.Message}");
            }
        }

        private void OnPlaying(object? sender, EventArgs e)
        {
            IsPlaying = true;
            PlaybackStarted?.Invoke(this, EventArgs.Empty);
            Logger.LogInfo("▶️ LibVLC Native: Video playing");
        }

        private void OnPaused(object? sender, EventArgs e)
        {
            IsPlaying = false;
            PlaybackPaused?.Invoke(this, EventArgs.Empty);
            Logger.LogInfo("⏸️ LibVLC Native: Video paused");
        }

        private void OnStopped(object? sender, EventArgs e)
        {
            IsPlaying = false;
            PlaybackStopped?.Invoke(this, EventArgs.Empty);
            Logger.LogInfo("⏹️ LibVLC Native: Video stopped");
        }

        private void OnLengthChanged(object? sender, MediaPlayerLengthChangedEventArgs e)
        {
            Duration = TimeSpan.FromMilliseconds(e.Length);
            DurationChanged?.Invoke(this, Duration);
            Logger.LogInfo($"⏱️ LibVLC Native: Duration changed to {Duration}");
        }

        private void OnPositionChanged(object? sender, MediaPlayerPositionChangedEventArgs e)
        {
            if (Duration.TotalMilliseconds > 0)
            {
                Position = TimeSpan.FromMilliseconds(e.Position * Duration.TotalMilliseconds);
            }
        }

        private void OnError(object? sender, EventArgs e)
        {
            Logger.LogError("❌ LibVLC Native: Playback error occurred");
            ErrorOccurred?.Invoke(this, "LibVLC playback error");
        }

        public void Dispose()
        {
            try
            {
                _mediaPlayer?.Stop();
                _mediaPlayer?.Dispose();
                _libVLC?.Dispose();
                Logger.LogInfo("🧹 LibVLC Native: Resources disposed");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error disposing LibVLC Native: {ex.Message}");
            }
        }
    }
}
