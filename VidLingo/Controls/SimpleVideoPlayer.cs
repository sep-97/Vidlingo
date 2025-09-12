using CommunityToolkit.Maui.Views;
using CommunityToolkit.Maui.Core.Primitives;
using CommunityToolkit.Maui.Core;
using VidLingo.Classes;
using System;

namespace VidLingo.Controls
{
    public class SimpleVideoPlayer : MediaElement
    {
        public static readonly BindableProperty VideoSourceProperty =
            BindableProperty.Create(
                nameof(VideoSource),
                typeof(string),
                typeof(SimpleVideoPlayer),
                null,
                propertyChanged: OnVideoSourceChanged);

        public string VideoSource
        {
            get => (string)GetValue(VideoSourceProperty);
            set => SetValue(VideoSourceProperty, value);
        }

        // Custom events
        public event EventHandler? VideoLoaded;
        public event EventHandler<string>? ErrorOccurred;
        public event EventHandler? PlaybackStarted;
        public event EventHandler? PlaybackPaused;
        public event EventHandler? PlaybackStopped;
        public event EventHandler? PlaybackEnded;
        public event EventHandler<TimeSpan>? DurationChanged;

        public SimpleVideoPlayer()
        {
            Logger.LogInfo("🎬 Enhanced SimpleVideoPlayer constructor started");
            
            // Enhanced MediaElement configuration for better codec support
            this.Aspect = Aspect.AspectFit;              // Better aspect ratio handling
            this.ShouldAutoPlay = false;                 // Don't auto-play
            this.ShouldShowPlaybackControls = false;    // Use custom controls
            this.ShouldKeepScreenOn = true;              // Keep screen on during playback
            this.ShouldLoopPlayback = false;             // Don't loop
            
            // Set volume to reasonable level
            this.Volume = 0.5;
            
            Logger.LogInfo("🎬 MediaElement configured for better codec support");
            
            // Subscribe to MediaElement events
            this.MediaOpened += OnMediaOpened;
            this.MediaFailed += (sender, e) => {
                Logger.LogError($"❌ Media failed: {e.ErrorMessage}");
                
                // More specific error handling
                if (e.ErrorMessage?.ToLower().Contains("hevc") == true || 
                    e.ErrorMessage?.ToLower().Contains("h265") == true ||
                    e.ErrorMessage?.ToLower().Contains("x265") == true)
                {
                    Logger.LogInfo("🔄 HEVC/x265 codec issue detected");
                    ErrorOccurred?.Invoke(this, "HEVC/x265 codec پشتیبانی نمی‌شود");
                }
                else if (e.ErrorMessage?.Contains("codec") == true || 
                         e.ErrorMessage?.Contains("format") == true)
                {
                    Logger.LogInfo("🔄 General codec/format issue detected");
                    ErrorOccurred?.Invoke(this, "فرمت ویدیو پشتیبانی نمی‌شود");
                }
                else
                {
                    ErrorOccurred?.Invoke(this, e.ErrorMessage ?? "خطای ناشناخته در پخش ویدیو");
                }
            };
            
            this.StateChanged += (sender, e) =>
            {
                Logger.LogInfo($"🎬 Media state changed: {e.NewState}");
                switch (e.NewState)
                {
                    case CommunityToolkit.Maui.Core.MediaElementState.Playing:
                        Logger.LogInfo("✅ Video started playing");
                        PlaybackStarted?.Invoke(this, EventArgs.Empty);
                        break;
                    case CommunityToolkit.Maui.Core.MediaElementState.Paused:
                        Logger.LogInfo("⏸️ Video paused");
                        PlaybackPaused?.Invoke(this, EventArgs.Empty);
                        break;
                    case CommunityToolkit.Maui.Core.MediaElementState.Stopped:
                        Logger.LogInfo("⏹️ Video stopped");
                        PlaybackStopped?.Invoke(this, EventArgs.Empty);
                        break;
                    case CommunityToolkit.Maui.Core.MediaElementState.Opening:
                        Logger.LogInfo("📂 Video opening...");
                        break;
                    case CommunityToolkit.Maui.Core.MediaElementState.Buffering:
                        Logger.LogInfo("⏳ Video buffering...");
                        break;
                    case CommunityToolkit.Maui.Core.MediaElementState.Failed:
                        Logger.LogError("❌ Video failed to load/play");
                        break;
                }
            };
            
            this.MediaEnded += (sender, e) => {
                Logger.LogInfo("🏁 Video playback ended");
                PlaybackEnded?.Invoke(this, EventArgs.Empty);
            };
            
            Logger.LogInfo("✅ Enhanced SimpleVideoPlayer initialized");
        }

        private static void OnVideoSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is SimpleVideoPlayer player && newValue is string source)
            {
                Logger.LogInfo($"Video source changed from '{oldValue}' to '{source}'");
                
                if (!string.IsNullOrEmpty(source))
                {
                    if (System.IO.File.Exists(source))
                    {
                        var fileInfo = new System.IO.FileInfo(source);
                        Logger.LogInfo($"Video file exists - Size: {fileInfo.Length} bytes, Extension: {fileInfo.Extension}");
                        
                        var mediaSource = MediaSource.FromFile(source);
                        player.Source = mediaSource;
                        Logger.LogInfo("MediaSource set successfully");
                    }
                    else
                    {
                        Logger.LogError($"Video file does not exist: {source}");
                    }
                }
                else
                {
                    Logger.LogInfo("Video source set to null or empty");
                    player.Source = null;
                }
            }
        }

        private void OnMediaOpened(object? sender, EventArgs e)
        {
            Logger.LogInfo($"Media opened successfully - Duration: {Duration}, Width: {Width}, Height: {Height}");
            Logger.LogInfo($"Media aspect ratio and size information logged");
            
            // Dynamic sizing based on video dimensions
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    if (Width > 0 && Height > 0)
                    {
                        Logger.LogInfo($"Setting dynamic size based on video dimensions: {Width}x{Height}");
                        
                        // Calculate aspect ratio
                        double aspectRatio = Width / Height;
                        Logger.LogInfo($"Video aspect ratio: {aspectRatio:F2}");
                        
                        // Set appropriate sizing based on aspect ratio
                        if (Height < 300) // Very wide/thin videos
                        {
                            Logger.LogInfo("Video is very thin, setting minimum height with AspectFit");
                            this.Aspect = Aspect.AspectFit;
                            this.HeightRequest = Math.Max(300, Height * 2); // At least 300px or 2x original
                            this.HorizontalOptions = LayoutOptions.Fill;
                            this.VerticalOptions = LayoutOptions.Center;
                        }
                        else if (aspectRatio > 3) // Ultra-wide videos
                        {
                            Logger.LogInfo("Ultra-wide video detected, using AspectFit with scrolling");
                            this.Aspect = Aspect.AspectFit;
                            this.HorizontalOptions = LayoutOptions.Fill;
                            this.VerticalOptions = LayoutOptions.Fill;
                        }
                        else // Normal aspect ratio videos
                        {
                            Logger.LogInfo("Normal aspect ratio, using AspectFit");
                            this.Aspect = Aspect.AspectFit;
                            this.HorizontalOptions = LayoutOptions.Fill;
                            this.VerticalOptions = LayoutOptions.Fill;
                        }
                    }
                    else
                    {
                        Logger.LogInfo("Video dimensions not available yet, using default sizing");
                        this.Aspect = Aspect.AspectFit;
                        this.HorizontalOptions = LayoutOptions.Fill;
                        this.VerticalOptions = LayoutOptions.Fill;
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Error setting dynamic video size: {ex.Message}");
                }
            });
            
            VideoLoaded?.Invoke(this, EventArgs.Empty);
            if (Duration != TimeSpan.Zero)
            {
                DurationChanged?.Invoke(this, Duration);
            }
        }

        private void OnMediaFailed(object? sender, CommunityToolkit.Maui.Core.MediaFailedEventArgs e)
        {
            ErrorOccurred?.Invoke(this, e.ErrorMessage ?? "Unknown error");
        }

        private void OnStateChanged(object? sender, CommunityToolkit.Maui.Core.MediaStateChangedEventArgs e)
        {
            switch (e.NewState)
            {
                case CommunityToolkit.Maui.Core.MediaElementState.Playing:
                    PlaybackStarted?.Invoke(this, EventArgs.Empty);
                    break;
                case CommunityToolkit.Maui.Core.MediaElementState.Paused:
                    PlaybackPaused?.Invoke(this, EventArgs.Empty);
                    break;
                case CommunityToolkit.Maui.Core.MediaElementState.Stopped:
                    PlaybackStopped?.Invoke(this, EventArgs.Empty);
                    break;
            }
        }

        // Control methods
        public new void Play()
        {
            base.Play();
        }

        public new void Pause()
        {
            base.Pause();
        }

        public new void Stop()
        {
            base.Stop();
        }

        public void SetPosition(TimeSpan position)
        {
            SeekTo(position);
        }

        public void SetPosition(double normalizedPosition)
        {
            if (Duration != TimeSpan.Zero)
            {
                var position = TimeSpan.FromMilliseconds(Duration.TotalMilliseconds * normalizedPosition);
                SeekTo(position);
            }
        }
    }
}
