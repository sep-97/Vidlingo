using CommunityToolkit.Maui.Views;
using CommunityToolkit.Maui.Core.Primitives;
using CommunityToolkit.Maui.Core;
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
            // Subscribe to MediaElement events
            this.MediaOpened += OnMediaOpened;
            this.MediaFailed += (sender, e) => ErrorOccurred?.Invoke(this, e.ErrorMessage ?? "Unknown error");
            this.StateChanged += (sender, e) =>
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
            };

            // Set default properties
            this.ShouldShowPlaybackControls = false;
            this.ShouldAutoPlay = false;
            this.ShouldLoopPlayback = false;
        }

        private static void OnVideoSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is SimpleVideoPlayer player && newValue is string source)
            {
                if (!string.IsNullOrEmpty(source) && System.IO.File.Exists(source))
                {
                    player.Source = MediaSource.FromFile(source);
                }
            }
        }

        private void OnMediaOpened(object? sender, EventArgs e)
        {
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
