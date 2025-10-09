using LibVLCSharp.Shared;
using LibVLCSharp.MAUI; // Use native VideoView for rendering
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
    private string? _currentSource;
    private bool _forceSoftwareDecode = false;
    private bool _hasRetriedSoftware = false;
    private bool _useWin32Vout = false;
    private bool _alternateVoutTried = false;
    private bool _hadVideoOutput = false;
    private bool _forceChromaRV32 = false;
    private VideoView? _videoView; // Native LibVLC video surface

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
                
                // Ensure VLC plugins path is set so video output plugins load correctly
                var baseDir = AppContext.BaseDirectory;
                var vlcRootDir = Path.Combine(baseDir, "libvlc", "win-x64");
                var vlcPluginsDir = Path.Combine(vlcRootDir, "plugins");
                if (Directory.Exists(vlcPluginsDir))
                {
                    Environment.SetEnvironmentVariable("VLC_PLUGIN_PATH", vlcPluginsDir);
                    Logger.LogInfo($"🧩 VLC plugin path: {vlcPluginsDir}");
                }
                else
                {
                    Logger.LogInfo($"⚠️ VLC plugins directory not found at: {vlcPluginsDir}");
                }

                // Configure LibVLC with optimized settings for HEVC 10-bit
                var libVlcOptions = new string[]
                {
                    "--intf=dummy",                    // No interface
                    "--no-video-title-show",          // Don't show video title
                    "--no-osd",                       // No on-screen display
                    "--disable-screensaver",          // Don't disable screensaver
                    "--no-video-deco",                // No window decoration
                    
                    // Explicit plugin path (if available)
                    Directory.Exists(vlcPluginsDir) ? $"--plugin-path={vlcPluginsDir}" : string.Empty,

                    // Hardware acceleration
                    "--avcodec-hw=any",               // Enable HW acceleration for all codecs
                    "--ffmpeg-hw",                    // Enable FFmpeg HW acceleration
                    "--no-d3d11va-zero-copy",         // Avoid zero-copy issues causing black screen
                    
                    // Video output - try multiple options
                    "--vout=direct3d11",              // Prefer D3D11 for WinUI3
                    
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
                // Prefer LibVLCSharp's native VideoView for reliable rendering
                _videoView = new VideoView
                {
                    MediaPlayer = _mediaPlayer,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill,
                    BackgroundColor = Colors.Black
                };

                // Wrap in a container in case we want overlays later
                _videoContainer = new Grid
                {
                    BackgroundColor = Colors.Black,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                };

                _videoContainer.Add(_videoView);
                Content = _videoContainer;

                Logger.LogInfo("✅ VideoView created and attached to MediaPlayer");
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
        
    // Using VideoView makes platform-specific HWND setup unnecessary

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

        private async void LoadVideo(string source)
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
                _currentSource = source;
                _hadVideoOutput = false;

                // Stop current playback
                _mediaPlayer?.Stop();

                // Detect codec information for optimized settings
                var (videoCodec, audioCodec, profile, bitDepth) = await VideoAnalyzer.GetVideoCodecInfoAsync(source);
                
                // Determine if this codec needs special handling
                bool isHighBitDepth = bitDepth > 8;
                bool isModernCodec = videoCodec.ToLower() switch
                {
                    "hevc" or "h265" => true,
                    "av1" => true,
                    "vp9" => true,
                    "vp8" => false,
                    _ => false
                };

                Logger.LogInfo($"🎬 Codec analysis: {videoCodec} {profile} {bitDepth}-bit, Modern: {isModernCodec}, High-bit: {isHighBitDepth}");

                // Create new media
                _media?.Dispose();
                _media = new Media(_libVLC, source, FromType.FromPath);
                
                // Apply codec-specific optimizations
                if (isModernCodec || isHighBitDepth)
                {
                    // For modern/high-bit codecs, prefer software decoding initially
                    _media.AddOption(":avcodec-hw=none");     // Force software decoding for compatibility
                    Logger.LogInfo("⚙️ Using software decoding for modern/high-bit codec");
                }
                else
                {
                    _media.AddOption(":avcodec-hw=any");      // Hardware acceleration for standard codecs
                }
                
                _media.AddOption(":no-audio-time-stretch");    // Better A/V sync
                _media.AddOption(":clock-jitter=0");           // Reduce jitter
                _media.AddOption(":clock-synchro=0");          // Better sync
                _media.AddOption(":no-d3d11va-zero-copy");     // Avoid zero-copy issues causing black screen
                
                // Codec-specific options
                if (videoCodec.ToLower() == "hevc" || videoCodec.ToLower() == "h265")
                {
                    _media.AddOption(":hevc-force-rext=1");    // Force HEVC range extensions for 10-bit
                    if (isHighBitDepth)
                    {
                        _media.AddOption(":chroma=RV32");     // Force RGBA output for 10-bit HEVC
                        Logger.LogInfo("⚙️ Applied HEVC 10-bit specific options");
                    }
                }
                else if (videoCodec.ToLower() == "av1")
                {
                    _media.AddOption(":av1-force-rext=1");     // Force AV1 range extensions
                    _media.AddOption(":chroma=RV32");         // Force RGBA for AV1 compatibility
                    Logger.LogInfo("⚙️ Applied AV1 specific options");
                }
                else if (videoCodec.ToLower() == "vp9")
                {
                    _media.AddOption(":vp9-force-rext=1");     // Force VP9 range extensions
                    if (isHighBitDepth)
                    {
                        _media.AddOption(":chroma=RV32");     // Force RGBA for VP9 10-bit
                    }
                    Logger.LogInfo("⚙️ Applied VP9 specific options");
                }
                
                // Additional options for better codec support
                _media.AddOption(":avcodec-fast=0");          // Don't skip frames for better quality
                _media.AddOption(":no-avcodec-dr");           // Disable direct rendering for compatibility
                _media.AddOption(":avcodec-skip-loop-filter=0"); // Don't skip loop filter
                
                // Prefer vout per current fallback state
                _media.AddOption(_useWin32Vout ? ":vout=win32" : ":vout=direct3d11");
                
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
                
                Logger.LogInfo("✅ Video loaded successfully in LibVLC with codec-optimized settings");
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
                // After a short delay, if no video output observed, try fallbacks
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await Task.Delay(2000);
                        if (!_hadVideoOutput && _currentSource != null)
                        {
                            if (!_hasRetriedSoftware)
                            {
                                Logger.LogInfo("🛠️ No video output after start. Switching to software decoding and retrying...");
                                _hasRetriedSoftware = true;
                                _forceSoftwareDecode = true;
                                LoadVideo(_currentSource);
                                await MainThread.InvokeOnMainThreadAsync(() => _mediaPlayer?.Play());
                                return;
                            }

                            if (!_alternateVoutTried)
                            {
                                Logger.LogInfo("🛠️ No video output with software. Switching to win32 vout and retrying...");
                                _alternateVoutTried = true;
                                _useWin32Vout = true;
                                LoadVideo(_currentSource);
                                await MainThread.InvokeOnMainThreadAsync(() => _mediaPlayer?.Play());
                                return;
                            }

                            // Note: chroma RV32 fallback moved to OnVout for better detection
                        }
                    }
                    catch (Exception ex2)
                    {
                        Logger.LogError($"Fallback timer error: {ex2.Message}");
                    }
                });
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
                _hadVideoOutput = e.Count > 0 || _hadVideoOutput;
                if (e.Count == 0)
                {
                    Logger.LogError("⚠️ LibVLC: No video output! This may cause black screen.");

                    // Auto-retry with software decoding once
                    if (!_hasRetriedSoftware && _currentSource != null)
                    {
                        _hasRetriedSoftware = true;
                        _forceSoftwareDecode = true;
                        Logger.LogInfo("🔁 Retrying playback with software decoding...");

                        try
                        {
                            LoadVideo(_currentSource);
                            // Resume if user had pressed Play
                            if (IsPlaying)
                            {
                                _mediaPlayer?.Play();
                            }
                        }
                        catch (Exception retryEx)
                        {
                            Logger.LogError($"❌ Retry with software decoding failed: {retryEx.Message}");
                            ErrorOccurred?.Invoke(this, "Retry with software decoding failed");
                        }
                        return;
                    }

                    // Try alternate vout (win32) if not already
                    if (!_alternateVoutTried && _currentSource != null)
                    {
                        _alternateVoutTried = true;
                        _useWin32Vout = true;
                        Logger.LogInfo("🔁 Retrying playback with win32 vout...");
                        try
                        {
                            LoadVideo(_currentSource);
                            if (IsPlaying)
                            {
                                _mediaPlayer?.Play();
                            }
                        }
                        catch (Exception retryEx2)
                        {
                            Logger.LogError($"❌ Retry with win32 vout failed: {retryEx2.Message}");
                            ErrorOccurred?.Invoke(this, "Retry with win32 vout failed");
                        }
                        return;
                    }

                    // Final fallback: force chroma RV32 for high-bit depth codecs
                    if (!_forceChromaRV32 && _currentSource != null)
                    {
                        _forceChromaRV32 = true;
                        Logger.LogInfo("🔁 Final fallback: Forcing chroma=RV32 for compatibility...");
                        try
                        {
                            LoadVideo(_currentSource);
                            if (IsPlaying)
                            {
                                _mediaPlayer?.Play();
                            }
                        }
                        catch (Exception retryEx3)
                        {
                            Logger.LogError($"❌ Retry with chroma RV32 failed: {retryEx3.Message}");
                            ErrorOccurred?.Invoke(this, "Retry with chroma RV32 failed");
                        }
                        return;
                    }

                    ErrorOccurred?.Invoke(this, "No video output - codec/GPU path may not be supported. Try converting video to H.264 MP4.");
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
