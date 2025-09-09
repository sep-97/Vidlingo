using Microsoft.Maui.Controls;
using CommunityToolkit.Maui.Views;
using CommunityToolkit.Maui.Core;
using System;
using System.IO;
using VidLingo.Classes;

namespace VidLingo.Controls
{
    /// <summary>
    /// Modern video        private void OnMediaFailed(object? sender, CommunityToolkit.Maui.Core.MediaFailedEventArgs e)player using CommunityToolkit.Maui.MediaElement
    /// بهترین راه‌حل برای پخش ویدیو در MAUI
    /// </summary>
    public class ModernVideoPlayer : ContentView
    {
        private MediaElement _mediaElement;
        private Grid _playerGrid;
        private StackLayout _controlsLayout;
        private Button _playPauseButton;
        private Button _stopButton;
        private Slider _positionSlider;
        private Label _timeLabel;
        private bool _isDragging = false;

        public static readonly BindableProperty VideoSourceProperty =
            BindableProperty.Create(
                nameof(VideoSource),
                typeof(string),
                typeof(ModernVideoPlayer),
                default(string),
                propertyChanged: OnVideoSourceChanged);

        public string VideoSource
        {
            get => (string)GetValue(VideoSourceProperty);
            set => SetValue(VideoSourceProperty, value);
        }

        private static void OnVideoSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is ModernVideoPlayer player && newValue is string source)
            {
                DebugHelper.LogVideoInfo($"ModernVideoPlayer: Video source changed to {source}");
                player.LoadVideo(source);
            }
        }

        public ModernVideoPlayer()
        {
            InitializePlayer();
            DebugHelper.LogVideoInfo("ModernVideoPlayer initialized");
        }

        private void InitializePlayer()
        {
            // ایجاد MediaElement
            _mediaElement = new MediaElement
            {
                BackgroundColor = Colors.Black,
                ShouldAutoPlay = false,
                ShouldShowPlaybackControls = false, // کنترل‌های سفارشی
                ShouldKeepScreenOn = true,
                ShouldLoopPlayback = false,
                Volume = 1.0,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };

            // Subscribe to events
            _mediaElement.MediaOpened += OnMediaOpened;
            _mediaElement.MediaEnded += OnMediaEnded;
            _mediaElement.MediaFailed += OnMediaFailed;
            _mediaElement.PositionChanged += OnPositionChanged;

            // ایجاد کنترل‌های سفارشی
            CreateCustomControls();

            // ایجاد layout اصلی
            _playerGrid = new Grid
            {
                BackgroundColor = Colors.Black,
                RowDefinitions =
                {
                    new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }, // ویدیو
                    new RowDefinition { Height = GridLength.Auto } // کنترل‌ها
                }
            };

            // اضافه کردن عناصر به Grid
            _playerGrid.Add(_mediaElement, 0, 0);
            _playerGrid.Add(_controlsLayout, 0, 1);

            Content = _playerGrid;
        }

        private void CreateCustomControls()
        {
            // دکمه Play/Pause
            _playPauseButton = new Button
            {
                Text = "▶",
                BackgroundColor = Colors.Transparent,
                TextColor = Colors.White,
                FontSize = 20,
                WidthRequest = 50
            };
            _playPauseButton.Clicked += OnPlayPauseClicked;

            // دکمه Stop
            _stopButton = new Button
            {
                Text = "⏹",
                BackgroundColor = Colors.Transparent,
                TextColor = Colors.White,
                FontSize = 20,
                WidthRequest = 50
            };
            _stopButton.Clicked += OnStopClicked;

            // Slider برای موقعیت
            _positionSlider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                ThumbColor = Colors.White,
                MinimumTrackColor = Colors.Blue,
                MaximumTrackColor = Colors.Gray,
                HorizontalOptions = LayoutOptions.FillAndExpand
            };
            _positionSlider.DragStarted += OnSliderDragStarted;
            _positionSlider.DragCompleted += OnSliderDragCompleted;
            _positionSlider.ValueChanged += OnSliderValueChanged;

            // برچسب زمان
            _timeLabel = new Label
            {
                Text = "00:00 / 00:00",
                TextColor = Colors.White,
                FontSize = 12,
                VerticalOptions = LayoutOptions.Center,
                WidthRequest = 100
            };

            // Layout کنترل‌ها
            _controlsLayout = new StackLayout
            {
                Orientation = StackOrientation.Horizontal,
                BackgroundColor = Color.FromRgba(0, 0, 0, 0.7),
                Padding = 10,
                Children =
                {
                    _playPauseButton,
                    _stopButton,
                    _positionSlider,
                    _timeLabel
                }
            };
        }

        private void LoadVideo(string videoPath)
        {
            try
            {
                if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath))
                {
                    DebugHelper.LogError($"Video file not found: {videoPath}");
                    return;
                }

                DebugHelper.LogVideoInfo($"Loading video: {videoPath}");
                
                // Set video source
                _mediaElement.Source = MediaSource.FromFile(videoPath);
                
                DebugHelper.LogVideoInfo("Video source set successfully");
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Failed to load video: {ex.Message}", ex);
            }
        }

        #region Event Handlers

        private void OnMediaOpened(object sender, EventArgs e)
        {
            DebugHelper.LogVideoInfo($"Media opened. Duration: {_mediaElement.Duration}");
            
            // Set slider maximum to duration
            _positionSlider.Maximum = _mediaElement.Duration.TotalSeconds;
            UpdateTimeLabel();
        }

        private void OnMediaEnded(object sender, EventArgs e)
        {
            DebugHelper.LogVideoInfo("Media playback ended");
            _playPauseButton.Text = "▶";
        }

        private void OnMediaFailed(object sender, MediaFailedEventArgs e)
        {
            DebugHelper.LogError($"Media failed: {e.ErrorMessage}");
        }

        private void OnPositionChanged(object sender, MediaPositionChangedEventArgs e)
        {
            if (!_isDragging)
            {
                _positionSlider.Value = e.Position.TotalSeconds;
                UpdateTimeLabel();
            }
        }

        private void OnPlayPauseClicked(object sender, EventArgs e)
        {
            try
            {
                if (_mediaElement.CurrentState == MediaElementState.Playing)
                {
                    _mediaElement.Pause();
                    _playPauseButton.Text = "▶";
                    DebugHelper.LogVideoInfo("Video paused");
                }
                else
                {
                    _mediaElement.Play();
                    _playPauseButton.Text = "⏸";
                    DebugHelper.LogVideoInfo("Video playing");
                }
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Play/Pause error: {ex.Message}");
            }
        }

        private void OnStopClicked(object sender, EventArgs e)
        {
            try
            {
                _mediaElement.Stop();
                _playPauseButton.Text = "▶";
                _positionSlider.Value = 0;
                UpdateTimeLabel();
                DebugHelper.LogVideoInfo("Video stopped");
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Stop error: {ex.Message}");
            }
        }

        private void OnSliderDragStarted(object sender, EventArgs e)
        {
            _isDragging = true;
        }

        private void OnSliderDragCompleted(object sender, EventArgs e)
        {
            _isDragging = false;
            
            try
            {
                var position = TimeSpan.FromSeconds(_positionSlider.Value);
                _mediaElement.SeekTo(position);
                DebugHelper.LogVideoInfo($"Seeked to: {position}");
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Seek error: {ex.Message}");
            }
        }

        private void OnSliderValueChanged(object sender, ValueChangedEventArgs e)
        {
            if (_isDragging)
            {
                UpdateTimeLabel();
            }
        }

        #endregion

        #region Public Methods

        public void Play()
        {
            _mediaElement?.Play();
        }

        public void Pause()
        {
            _mediaElement?.Pause();
        }

        public void Stop()
        {
            _mediaElement?.Stop();
        }

        public void SeekTo(TimeSpan position)
        {
            _mediaElement?.SeekTo(position);
        }

        #endregion

        #region Helper Methods

        private void UpdateTimeLabel()
        {
            var currentPosition = TimeSpan.FromSeconds(_positionSlider.Value);
            var duration = _mediaElement?.Duration ?? TimeSpan.Zero;
            
            _timeLabel.Text = $"{FormatTime(currentPosition)} / {FormatTime(duration)}";
        }

        private string FormatTime(TimeSpan time)
        {
            if (time.TotalHours >= 1)
                return time.ToString(@"hh\:mm\:ss");
            else
                return time.ToString(@"mm\:ss");
        }

        #endregion
    }
}
