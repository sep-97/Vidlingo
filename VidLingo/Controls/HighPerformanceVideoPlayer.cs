using Microsoft.Maui.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Threading;
using System.Threading.Tasks;
using VidLingo.Classes;

namespace VidLingo.Controls
{
    /// <summary>
    /// کنترل ویدیو پلیر بهینه شده با پشتیبانی کامل کدک‌ها
    /// </summary>
    public class HighPerformanceVideoPlayer : ContentView
    {
        private OptimizedVideoRenderer? _renderer;
        private Grid _playerGrid = null!;
        private StackLayout _controlsLayout = null!;
        private Button _playPauseButton = null!;
        private Button _stopButton = null!;
        private Slider _positionSlider = null!;
        private Label _timeLabel = null!;
        private Label _statusLabel = null!;
        private Microsoft.UI.Xaml.Controls.Image _imageDisplay = null!;
        
        private CancellationTokenSource? _playbackCts;
        private bool _isPlaying = false;
        private bool _isDragging = false;
        private TimeSpan _currentPosition = TimeSpan.Zero;
        
        // Bindable Properties
        public static readonly BindableProperty VideoSourceProperty =
            BindableProperty.Create(
                nameof(VideoSource),
                typeof(string),
                typeof(HighPerformanceVideoPlayer),
                default(string),
                propertyChanged: OnVideoSourceChanged);

        public static readonly BindableProperty RendererSettingsProperty =
            BindableProperty.Create(
                nameof(RendererSettings),
                typeof(VideoRendererSettings),
                typeof(HighPerformanceVideoPlayer),
                VideoRendererSettings.Default);

        public string VideoSource
        {
            get => (string)GetValue(VideoSourceProperty);
            set => SetValue(VideoSourceProperty, value);
        }

        public VideoRendererSettings RendererSettings
        {
            get => (VideoRendererSettings)GetValue(RendererSettingsProperty);
            set => SetValue(RendererSettingsProperty, value);
        }

        // Events
        public event EventHandler? PlaybackStarted;
        public event EventHandler? PlaybackPaused;
        public event EventHandler? PlaybackStopped;
        public event EventHandler<TimeSpan>? PositionChanged;
        public event EventHandler? VideoLoaded;
        public event EventHandler<string>? ErrorOccurred;

        public HighPerformanceVideoPlayer()
        {
            InitializePlayer();
            DebugHelper.LogInfo("HighPerformanceVideoPlayer initialized");
        }

        private static void OnVideoSourceChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is HighPerformanceVideoPlayer player && newValue is string source)
            {
                DebugHelper.LogVideoInfo($"HighPerformanceVideoPlayer: Video source changed to {source}");
                _ = player.LoadVideoAsync(source);
            }
        }

        private void InitializePlayer()
        {
            // ایجاد کنترل نمایش تصویر
            _imageDisplay = new Microsoft.UI.Xaml.Controls.Image
            {
                Stretch = Microsoft.UI.Xaml.Media.Stretch.Uniform,
                HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Center,
                VerticalAlignment = Microsoft.UI.Xaml.VerticalAlignment.Center
            };

            // ایجاد کنترل‌های پخش
            CreateCustomControls();

            // ایجاد layout اصلی
            _playerGrid = new Grid
            {
                BackgroundColor = Colors.Black,
                RowDefinitions =
                {
                    new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }, // ویدیو
                    new RowDefinition { Height = GridLength.Auto }, // وضعیت
                    new RowDefinition { Height = GridLength.Auto } // کنترل‌ها
                }
            };

            // اضافه کردن عناصر به Grid
            var imageView = new ContentView 
            { 
                Content = new Label { Text = "Loading...", TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center }
            };
            
            _playerGrid.Add(imageView, 0, 0);
            _playerGrid.Add(_statusLabel, 0, 1);
            _playerGrid.Add(_controlsLayout, 0, 2);

            Content = _playerGrid;
        }

        private void CreateCustomControls()
        {
            // دکمه Play/Pause
            _playPauseButton = new Button
            {
                Text = "▶",
                FontSize = 20,
                WidthRequest = 60,
                HeightRequest = 40,
                BackgroundColor = Color.FromArgb("#333333"),
                TextColor = Colors.White
            };
            _playPauseButton.Clicked += OnPlayPauseClicked;

            // دکمه Stop
            _stopButton = new Button
            {
                Text = "⏹",
                FontSize = 20,
                WidthRequest = 60,
                HeightRequest = 40,
                BackgroundColor = Color.FromArgb("#333333"),
                TextColor = Colors.White
            };
            _stopButton.Clicked += OnStopClicked;

            // Slider موقعیت
            _positionSlider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                ThumbColor = Colors.White,
                MinimumTrackColor = Colors.Blue,
                MaximumTrackColor = Colors.Gray,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Fill
            };
            _positionSlider.DragStarted += (s, e) => _isDragging = true;
            _positionSlider.DragCompleted += OnSliderDragCompleted;

            // برچسب زمان
            _timeLabel = new Label
            {
                Text = "00:00 / 00:00",
                TextColor = Colors.White,
                FontSize = 14,
                VerticalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center,
                WidthRequest = 120
            };

            // برچسب وضعیت
            _statusLabel = new Label
            {
                Text = "Ready",
                TextColor = Colors.LightGray,
                FontSize = 12,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(5)
            };

            // Layout کنترل‌ها
            _controlsLayout = new StackLayout
            {
                Orientation = StackOrientation.Horizontal,
                BackgroundColor = Color.FromArgb("#1a1a1a"),
                Padding = new Thickness(10, 5),
                Spacing = 10,
                Children = 
                {
                    _playPauseButton,
                    _stopButton,
                    _positionSlider,
                    _timeLabel
                }
            };
        }

        public async Task LoadVideoAsync(string videoPath)
        {
            try
            {
                UpdateStatus("Loading video...");
                
                // آزادسازی renderer قبلی
                _renderer?.Dispose();
                
                // ایجاد renderer جدید
                _renderer = new OptimizedVideoRenderer(videoPath, RendererSettings);
                
                var initialized = await _renderer.InitializeAsync();
                if (!initialized)
                {
                    UpdateStatus("Failed to load video");
                    ErrorOccurred?.Invoke(this, "Failed to initialize video renderer");
                    return;
                }

                // به‌روزرسانی UI
                var duration = _renderer.Duration;
                _positionSlider.Maximum = duration.TotalSeconds;
                UpdateTimeLabel(TimeSpan.Zero, duration);
                UpdateStatus($"Video loaded - {_renderer.MediaInfo.PrimaryVideoStream.CodecName}");
                
                VideoLoaded?.Invoke(this, EventArgs.Empty);
                
                DebugHelper.LogVideoInfo($"Video loaded successfully: {videoPath}");
                DebugHelper.LogVideoInfo($"Duration: {duration}, Codec: {_renderer.MediaInfo.PrimaryVideoStream.CodecName}");
            }
            catch (Exception ex)
            {
                UpdateStatus("Error loading video");
                ErrorOccurred?.Invoke(this, $"Error loading video: {ex.Message}");
                DebugHelper.LogError($"Error loading video: {ex.Message}", ex);
            }
        }

        private async void OnPlayPauseClicked(object? sender, EventArgs e)
        {
            if (_renderer == null || !_renderer.IsInitialized)
            {
                UpdateStatus("No video loaded");
                return;
            }

            if (_isPlaying)
            {
                await PauseAsync();
            }
            else
            {
                await PlayAsync();
            }
        }

        public async Task PlayAsync()
        {
            if (_isPlaying || _renderer == null) return;

            try
            {
                UpdateStatus("Starting playback...");
                _isPlaying = true;
                _playPauseButton.Text = "⏸";
                
                _playbackCts = new CancellationTokenSource();
                
                // شروع rendering
                await _renderer.StartRenderingAsync(_currentPosition, _playbackCts.Token);
                
                // شروع حلقه پخش
                _ = Task.Run(() => PlaybackLoop(_playbackCts.Token), _playbackCts.Token);
                
                UpdateStatus("Playing");
                PlaybackStarted?.Invoke(this, EventArgs.Empty);
                
                DebugHelper.LogVideoInfo("Playback started");
            }
            catch (Exception ex)
            {
                _isPlaying = false;
                _playPauseButton.Text = "▶";
                UpdateStatus("Error starting playback");
                ErrorOccurred?.Invoke(this, $"Error starting playback: {ex.Message}");
                DebugHelper.LogError($"Error starting playback: {ex.Message}", ex);
            }
        }

        public async Task PauseAsync()
        {
            if (!_isPlaying) return;

            _isPlaying = false;
            _playPauseButton.Text = "▶";
            _playbackCts?.Cancel();
            
            UpdateStatus("Paused");
            PlaybackPaused?.Invoke(this, EventArgs.Empty);
            
            DebugHelper.LogVideoInfo("Playback paused");
        }

        public async Task StopAsync()
        {
            if (!_isPlaying && _currentPosition == TimeSpan.Zero) return;

            _isPlaying = false;
            _playPauseButton.Text = "▶";
            _playbackCts?.Cancel();
            
            _currentPosition = TimeSpan.Zero;
            _positionSlider.Value = 0;
            UpdateTimeLabel(_currentPosition, _renderer?.Duration ?? TimeSpan.Zero);
            
            _renderer?.Stop();
            
            UpdateStatus("Stopped");
            PlaybackStopped?.Invoke(this, EventArgs.Empty);
            
            DebugHelper.LogVideoInfo("Playback stopped");
        }

        private async Task PlaybackLoop(CancellationToken cancellationToken)
        {
            if (_renderer?.MediaInfo?.PrimaryVideoStream == null) return;
            
            var frameRate = _renderer.MediaInfo.PrimaryVideoStream.FrameRate;
            var frameInterval = TimeSpan.FromMilliseconds(1000.0 / frameRate);
            
            try
            {
                while (_isPlaying && !cancellationToken.IsCancellationRequested)
                {
                    if (_currentPosition >= _renderer.Duration)
                    {
                        // پایان ویدیو
                        Dispatcher.Dispatch(async () => await StopAsync());
                        break;
                    }

                    // دریافت فریم
                    var frame = await _renderer.GetFrameAsync(_currentPosition, cancellationToken);
                    if (frame != null)
                    {
                        Dispatcher.Dispatch(() =>
                        {
                            // نمایش فریم
                            if (_imageDisplay != null)
                            {
                                _imageDisplay.Source = frame;
                            }
                            
                            // به‌روزرسانی موقعیت
                            if (!_isDragging)
                            {
                                _positionSlider.Value = _currentPosition.TotalSeconds;
                                UpdateTimeLabel(_currentPosition, _renderer.Duration);
                                PositionChanged?.Invoke(this, _currentPosition);
                            }
                        });
                    }

                    _currentPosition = _currentPosition.Add(frameInterval);
                    await Task.Delay(frameInterval, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                DebugHelper.LogInfo("Playback loop cancelled");
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Error in playback loop: {ex.Message}", ex);
                Dispatcher.Dispatch(() =>
                {
                    UpdateStatus("Playback error");
                    ErrorOccurred?.Invoke(this, $"Playback error: {ex.Message}");
                });
            }
        }

        private async void OnSliderDragCompleted(object? sender, EventArgs e)
        {
            _isDragging = false;
            var newPosition = TimeSpan.FromSeconds(_positionSlider.Value);
            await SeekAsync(newPosition);
        }

        public async Task SeekAsync(TimeSpan position)
        {
            if (_renderer == null || !_renderer.IsInitialized) return;

            _currentPosition = position;
            UpdateTimeLabel(_currentPosition, _renderer.Duration);
            
            if (_isPlaying)
            {
                _playbackCts?.Cancel();
                _playbackCts = new CancellationTokenSource();
                await _renderer.StartRenderingAsync(_currentPosition, _playbackCts.Token);
                _ = Task.Run(() => PlaybackLoop(_playbackCts.Token), _playbackCts.Token);
            }
            
            DebugHelper.LogVideoInfo($"Seeked to position: {position}");
        }

        private void OnStopClicked(object? sender, EventArgs e)
        {
            _ = StopAsync();
        }

        private void UpdateTimeLabel(TimeSpan current, TimeSpan total)
        {
            _timeLabel.Text = $"{current:mm\\:ss} / {total:mm\\:ss}";
        }

        private void UpdateStatus(string status)
        {
            _statusLabel.Text = status;
        }

        protected override void OnParentSet()
        {
            base.OnParentSet();
            
            if (Parent == null)
            {
                // Cleanup when removed from parent
                _playbackCts?.Cancel();
                _renderer?.Dispose();
            }
        }

        // خصوصیات عمومی
        public bool IsPlaying => _isPlaying;
        public TimeSpan CurrentPosition => _currentPosition;
        public TimeSpan Duration => _renderer?.Duration ?? TimeSpan.Zero;
        public bool IsVideoLoaded => _renderer?.IsInitialized ?? false;
    }
}
