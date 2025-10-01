using LibVLCSharp.Shared;
using Microsoft.Maui.Controls;
using System;
using System.IO;
using System.Runtime.InteropServices;
using VidLingo.Classes;

namespace VidLingo.Controls
{
    public class LibVLCVideoPlayer : ContentView
    {
        private LibVLC? _libVLC;
        private MediaPlayer? _mediaPlayer;
        private Media? _media;
        private Grid? _videoContainer;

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
                Logger.LogInfo("🎬 LibVLC Core initialized");
                
                // Configure LibVLC with optimized settings for HEVC 10-bit
                var libVlcOptions = new string[]
                {
                    "--intf=dummy",                    // No interface
                    "--no-video-title-show",          // Don't show video title
                    "--no-osd",                       // No on-screen display
                    "--disable-screensaver",          // Don't disable screensaver
                    "--no-video-deco",                // No window decoration
                    
                    // Hardware acceleration
                    "--avcodec-hw=any",               // Enable HW acceleration for all codecs
                    "--ffmpeg-hw",                    // Enable FFmpeg HW acceleration
                    
                    // Video output - try multiple options
                    "--vout=direct3d11,directdraw,win32", // Multiple fallback video outputs
                    
                    // Codec settings
                    "--avcodec-threads=0",            // Auto-detect optimal thread count
                    "--codec=avcodec,all",            // Use avcodec for all formats
                    
                    // Performance
                    "--network-caching=1000",
                    "--file-caching=300",
                    "--live-caching=300",
                    "--clock-jitter=0",
                    "--clock-synchro=0",
                    
                    // Video rendering
                    "--video-on-top",                 // Keep video on top
                    "--no-skip-frames",               // Don't skip frames
                    "--no-drop-late-frames",          // Don't drop late frames
                    
                    // Debug
                    "--verbose=2"                     // More verbose logging
                };
                
                _libVLC = new LibVLC(libVlcOptions);
                Logger.LogInfo($"✅ LibVLC instance created with {libVlcOptions.Length} options");
                
                _mediaPlayer = new MediaPlayer(_libVLC);
                Logger.LogInfo("✅ MediaPlayer instance created");
                
                // Subscribe to events
                _mediaPlayer.Playing += OnPlaying;
                _mediaPlayer.Paused += OnPaused;
                _mediaPlayer.Stopped += OnStopped;
                _mediaPlayer.LengthChanged += OnLengthChanged;
                _mediaPlayer.PositionChanged += OnPositionChanged;
                _mediaPlayer.EncounteredError += OnError;
                _mediaPlayer.ESAdded += OnESAdded;           // Track audio/video streams
                _mediaPlayer.ESSelected += OnESSelected;     // Track selected streams
                _mediaPlayer.Vout += OnVout;                 // Track video output
                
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
            try
            {
                // Create a Grid container for video rendering
                _videoContainer = new Grid
                {
                    BackgroundColor = Colors.Black,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                };
                
                Content = _videoContainer;
                
                Logger.LogInfo("✅ Video container created - will use platform-specific rendering");
                
                // Set hwnd will be done in platform handler after view is loaded
                this.HandlerChanged += OnHandlerChangedForVideo;
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Failed to create video surface: {ex.Message}");
                
                // Fallback to error message
                var errorContainer = new Border
                {
                    BackgroundColor = Colors.Black,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill,
                    Content = new Label
                    {
                        Text = $"❌ Video Surface Error:\n{ex.Message}",
                        TextColor = Colors.Red,
                        HorizontalOptions = LayoutOptions.Center,
                        VerticalOptions = LayoutOptions.Center,
                        HorizontalTextAlignment = TextAlignment.Center,
                        FontSize = 12
                    }
                };
                
                Content = errorContainer;
            }
        }
        
        private void OnHandlerChangedForVideo(object? sender, EventArgs e)
        {
            if (Handler?.PlatformView != null)
            {
                Logger.LogInfo("🎬 Platform view available, setting up video output");
                
                // Try to get native window handle for video rendering
                try
                {
#if WINDOWS
                    SetupWindowsVideoOutput();
#else
                    Logger.LogInfo("⚠️ Platform-specific video output not implemented for this platform");
#endif
                }
                catch (Exception ex)
                {
                    Logger.LogError($"❌ Failed to setup platform video output: {ex.Message}");
                }
            }
        }

#if WINDOWS
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string className, string windowTitle);

        private void SetupWindowsVideoOutput()
        {
            try
            {
                if (_mediaPlayer == null || Handler?.PlatformView == null)
                {
                    Logger.LogInfo("⚠️ MediaPlayer or PlatformView is null");
                    return;
                }

                // Get the native window handle
                var platformView = Handler.PlatformView;
                var hwnd = IntPtr.Zero;

                // Try to get HWND from platform view
                if (platformView is Microsoft.UI.Xaml.FrameworkElement element)
                {
                    // WinUI3 approach - get window handle
                    var window = Microsoft.UI.Xaml.Window.Current;
                    if (window != null)
                    {
                        var windowNative = WinRT.Interop.WindowNative.GetWindowHandle(window);
                        Logger.LogInfo($"🎬 Got Window HWND: {windowNative}");
                        
                        // Set the window handle for LibVLC
                        _mediaPlayer.Hwnd = windowNative;
                        Logger.LogInfo("✅ Set HWND for LibVLC MediaPlayer");
                    }
                    else
                    {
                        Logger.LogInfo("⚠️ Could not get current window");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Failed to setup Windows video output: {ex.Message}");
            }
        }
#endif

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
                
                // Add media options for better codec support
                _media.AddOption(":avcodec-hw=any");           // Hardware acceleration
                _media.AddOption(":no-audio-time-stretch");    // Better A/V sync
                _media.AddOption(":clock-jitter=0");           // Reduce jitter
                _media.AddOption(":clock-synchro=0");          // Better sync
                
                // Enable specific codec support
                _media.AddOption(":codec=avcodec");
                _media.AddOption(":avcodec-threads=0");        // Auto thread count
                
                // Set media to player
                if (_media != null && _mediaPlayer != null)
                {
                    _mediaPlayer.Media = _media;
                    
                    // Ensure video output is enabled
                    if (_mediaPlayer.VideoTrackCount == 0)
                    {
                        Logger.LogInfo("⚠️ No video tracks detected initially");
                    }
                }
                
                Logger.LogInfo("✅ Video loaded successfully in LibVLC with enhanced codec support");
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

        private void OnESAdded(object? sender, MediaPlayerESAddedEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var trackType = e.Type == TrackType.Audio ? "Audio" : 
                               e.Type == TrackType.Video ? "Video" : 
                               e.Type == TrackType.Text ? "Subtitle" : "Unknown";
                Logger.LogInfo($"🎬 LibVLC: {trackType} track added (ID: {e.Id})");
            });
        }

        private void OnESSelected(object? sender, MediaPlayerESSelectedEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var trackType = e.Type == TrackType.Audio ? "Audio" : 
                               e.Type == TrackType.Video ? "Video" : 
                               e.Type == TrackType.Text ? "Subtitle" : "Unknown";
                Logger.LogInfo($"✅ LibVLC: {trackType} track selected (ID: {e.Id})");
            });
        }

        private void OnVout(object? sender, MediaPlayerVoutEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Logger.LogInfo($"📺 LibVLC: Video output initialized (Count: {e.Count})");
                if (e.Count == 0)
                {
                    Logger.LogError("⚠️ LibVLC: No video output! This may cause black screen.");
                    ErrorOccurred?.Invoke(this, "No video output - codec may not be supported");
                }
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
