using CommunityToolkit.Maui.Views;
using CommunityToolkit.Maui.Core.Primitives;
using CommunityToolkit.Maui.Core;
using System;
using Microsoft.Maui;

namespace VidLingo.Controls
{
    public class ModernVideoPlayer : MediaElement
    {
        public new static readonly BindableProperty SourceProperty =
            BindableProperty.Create(
                nameof(Source),
                typeof(string),
                typeof(ModernVideoPlayer),
                null,
                propertyChanged: OnSourceChanged);

        public new static readonly BindableProperty VolumeProperty =
            BindableProperty.Create(
                nameof(Volume),
                typeof(double),
                typeof(ModernVideoPlayer),
                0.5,
                propertyChanged: OnVolumeChanged);

        public new static readonly BindableProperty PositionProperty =
            BindableProperty.Create(
                nameof(Position),
                typeof(TimeSpan),
                typeof(ModernVideoPlayer),
                TimeSpan.Zero,
                BindingMode.TwoWay);

        public new string Source
        {
            get => (string)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        public new double Volume
        {
            get => (double)GetValue(VolumeProperty);
            set => SetValue(VolumeProperty, value);
        }

        public new TimeSpan Position
        {
            get => (TimeSpan)GetValue(PositionProperty);
            set => SetValue(PositionProperty, value);
        }

        // Custom events
        public event EventHandler? VideoLoaded;
        public event EventHandler<string>? ErrorOccurred;
        public event EventHandler? PlaybackStarted;
        public event EventHandler? PlaybackPaused;
        public event EventHandler? PlaybackStopped;
        public event EventHandler? PlaybackEnded;
        public event EventHandler<TimeSpan>? DurationChanged;

        public ModernVideoPlayer()
        {
            // Subscribe to MediaElement events
            this.MediaOpened += OnMediaOpened;
            this.MediaFailed += OnMediaFailed;
            this.StateChanged += OnStateChanged;
            this.PositionChanged += OnPositionChanged;

            // Set default properties
            this.ShouldShowPlaybackControls = false;
            this.ShouldAutoPlay = false;
            this.ShouldLoopPlayback = false;
        }

        private static void OnSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ModernVideoPlayer player && newValue is string source)
            {
                if (!string.IsNullOrEmpty(source) && System.IO.File.Exists(source))
                {
                    player.Source = MediaSource.FromFile(source);
                }
            }
        }

        private static void OnVolumeChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ModernVideoPlayer player && newValue is double volume)
            {
                player.Volume = volume;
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
            ErrorOccurred?.Invoke(this, e.ErrorMessage);
        }

        private void OnStateChanged(object? sender, CommunityToolkit.Maui.Core.MediaStateChangedEventArgs e)
        {
            switch (e.NewState)
            {
                case MediaElementState.Playing:
                    PlaybackStarted?.Invoke(this, EventArgs.Empty);
                    break;
                case MediaElementState.Paused:
                    PlaybackPaused?.Invoke(this, EventArgs.Empty);
                    break;
                case MediaElementState.Stopped:
                    PlaybackStopped?.Invoke(this, EventArgs.Empty);
                    break;
            }
        }

        private void OnPositionChanged(object? sender, CommunityToolkit.Maui.Core.MediaPositionChangedEventArgs e)
        {
            Position = e.Position;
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
