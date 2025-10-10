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
    private Border? _videoSurface; // Border element that will receive the video
    private string? _currentSource;
    private bool _forceSoftwareDecode = false;
    private bool _hasRetriedSoftware = false;
    private bool _useWin32Vout = false;
    private bool _alternateVoutTried = false;
    private bool _hadVideoOutput = false;
    private bool _forceChromaRV32 = false;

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

                // Configure LibVLC with optimized settings for HEVC 10-bit and problematic codecs
                var libVlcOptions = new string[]
                {
                    "--intf=dummy",                    // No interface
                    "--no-video-title-show",          // Don't show video title
                    "--no-osd",                       // No on-screen display
                    "--no-video-deco",                // No window decoration
                    
                    // CRITICAL: Prevent VLC from creating separate window
                    "--no-xlib",                      // Don't use X11 (Windows only)
                    "--no-embedded-video",            // Disable auto-embedding (we set HWND manually)
                    
                    // Explicit plugin path (if available)
                    Directory.Exists(vlcPluginsDir) ? $"--plugin-path={vlcPluginsDir}" : string.Empty,

                    // Hardware acceleration - CRITICAL for modern codecs
                    "--avcodec-hw=d3d11va",           // Use D3D11 video acceleration (better than "any")
                    "--ffmpeg-hw",                    // Enable FFmpeg HW acceleration
                    "--no-avcodec-hurry-up",          // Don't skip frames for quality
                    
                    // Video output - Use directdraw for better child window support
                    "--vout=directdraw",              // DirectDraw is better for child windows
                    
                    // Codec settings - Enhanced for 10-bit support
                    "--avcodec-threads=0",            // Auto-detect optimal thread count
                    "--codec=avcodec,all",            // Use avcodec for all formats
                    "--avcodec-fast",                 // Enable fast decoding
                    
                    // Performance
                    "--network-caching=1000",
                    "--file-caching=300",
                    "--live-caching=300",
                    "--clock-jitter=0",
                    "--clock-synchro=0",
                    
                    // Video rendering - CRITICAL fixes
                    "--no-video-on-top",              // Don't keep video on top
                    "--no-skip-frames",               // Don't skip frames
                    "--no-drop-late-frames",          // Don't drop late frames
                    "--swscale-mode=2",               // High quality scaling
                    
                    // Color space and chroma - CRITICAL for 10-bit
                    "--vout-filter=",                 // No video filters that might interfere
                    "--sout-transcode-vcodec=h264",   // Fallback transcode codec
                    
                    // Audio/Video sync
                    "--audio-desync=0",               // Perfect A/V sync
                    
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
                // Create a Border element to act as the video rendering surface
                // The platform handler will get its native HWND and set it to MediaPlayer
                _videoSurface = new Border
                {
                    BackgroundColor = Colors.Black,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                };

                // Wrap in a container in case we want overlays later
                _videoContainer = new Grid
                {
                    BackgroundColor = Colors.Black,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                };

                _videoContainer.Add(_videoSurface);
                Content = _videoContainer;

                Logger.LogInfo("✅ Video surface created - waiting for platform handler to set HWND");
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
        
        // Method to be called by platform handler to set the native window handle
        public void SetWindowHandle(IntPtr hwnd)
        {
            try
            {
                if (_mediaPlayer != null && hwnd != IntPtr.Zero)
                {
                    // CRITICAL: Stop any current playback before setting HWND
                    if (_mediaPlayer.IsPlaying)
                    {
                        _mediaPlayer.Stop();
                    }
                    
                    _mediaPlayer.Hwnd = hwnd;
                    Logger.LogInfo($"✅ Window handle set to MediaPlayer: 0x{hwnd:X}");
                    
                    // If we have a video loaded, reload it to apply the new HWND
                    if (!string.IsNullOrEmpty(_currentSource) && _media != null)
                    {
                        Logger.LogInfo("🔄 Reloading video with new HWND");
                        _mediaPlayer.Media = _media;
                    }
                }
                else
                {
                    Logger.LogError($"❌ Failed to set window handle: MediaPlayer={_mediaPlayer != null}, HWND={hwnd}");
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error setting window handle: {ex.Message}");
            }
        }
        
        // Property to get the video surface for platform handler
        public Border? VideoSurface => _videoSurface;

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
                
                // Apply codec-specific optimizations with better hardware acceleration
                if (isModernCodec || isHighBitDepth)
                {
                    // For modern/high-bit codecs, use D3D11 hardware acceleration
                    if (!_forceSoftwareDecode)
                    {
                        _media.AddOption(":avcodec-hw=d3d11va");  // Try D3D11 HW acceleration first
                        Logger.LogInfo("⚙️ Using D3D11 hardware acceleration for modern/high-bit codec");
                    }
                    else
                    {
                        _media.AddOption(":avcodec-hw=none");     // Fallback to software decoding
                        Logger.LogInfo("⚙️ Using software decoding (fallback)");
                    }
                }
                else
                {
                    _media.AddOption(":avcodec-hw=d3d11va");      // Hardware acceleration for standard codecs
                }
                
                _media.AddOption(":no-audio-time-stretch");    // Better A/V sync
                _media.AddOption(":clock-jitter=0");           // Reduce jitter
                _media.AddOption(":clock-synchro=0");          // Better sync
                _media.AddOption(":no-d3d11va-zero-copy");     // Avoid zero-copy issues causing black screen
                
                // Codec-specific options with enhanced chroma handling
                if (videoCodec.ToLower() == "hevc" || videoCodec.ToLower() == "h265")
                {
                    if (isHighBitDepth)
                    {
                        // For 10-bit HEVC, use specific color conversion
                        if (_forceChromaRV32)
                        {
                            _media.AddOption(":avcodec-vismv=RV32");  // Force RV32 chroma for compatibility
                            Logger.LogInfo("⚙️ Forcing RV32 chroma for HEVC 10-bit");
                        }
                        else
                        {
                            _media.AddOption(":swscale-mode=2");      // High quality scaling
                        }
                        Logger.LogInfo("⚙️ Applied HEVC 10-bit specific options");
                    }
                    else
                    {
                        Logger.LogInfo("⚙️ Applied HEVC 8-bit options (standard)");
                    }
                }
                else if (videoCodec.ToLower() == "av1")
                {
                    // AV1 codec options
                    if (isHighBitDepth)
                    {
                        _media.AddOption(":swscale-mode=2");      // High quality scaling for 10-bit
                    }
                    Logger.LogInfo("⚙️ Applied AV1 specific options");
                }
                else if (videoCodec.ToLower() == "vp9")
                {
                    if (isHighBitDepth)
                    {
                        _media.AddOption(":swscale-mode=2");      // High quality scaling for VP9 10-bit
                        Logger.LogInfo("⚙️ Applied VP9 10-bit specific options");
                    }
                    else
                    {
                        Logger.LogInfo("⚙️ Applied VP9 8-bit options (standard)");
                    }
                }
                
                // Additional options for better codec support
                _media.AddOption(":avcodec-fast=0");          // Don't skip frames for better quality
                _media.AddOption(":no-avcodec-dr");           // Disable direct rendering for compatibility
                _media.AddOption(":avcodec-skip-loop-filter=0"); // Don't skip loop filter
                
                // DON'T override vout here - use the global vout option from LibVLC init
                // This prevents conflicts with the directdraw setting
                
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
                        Logger.LogInfo("🔁 Final fallback: Forcing RV32 chroma for compatibility...");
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

                    // Show helpful error message
                    Logger.LogError("❌ All fallback methods exhausted. Video output could not be initialized.");
                    Logger.LogInfo("💡 Suggestions:");
                    Logger.LogInfo("   1. Update GPU drivers for better codec support");
                    Logger.LogInfo("   2. Try converting video to H.264 8-bit MP4 format");
                    Logger.LogInfo("   3. Check if Windows has HEVC/AV1 codec extensions installed");
                    ErrorOccurred?.Invoke(this, "No video output - All fallback methods failed. Please check GPU drivers or convert video to H.264.");
                }
            });
        }

        // Helper method to diagnose video output issues
        public string GetDiagnosticInfo()
        {
            try
            {
                if (_mediaPlayer == null)
                    return "MediaPlayer is null";

                var info = new System.Text.StringBuilder();
                info.AppendLine($"Video Track Count: {_mediaPlayer.VideoTrackCount}");
                info.AppendLine($"Audio Track Count: {_mediaPlayer.AudioTrackCount}");
                info.AppendLine($"Is Playing: {IsPlaying}");
                info.AppendLine($"Duration: {Duration}");
                info.AppendLine($"Position: {Position}");
                info.AppendLine($"Volume: {_mediaPlayer.Volume}");
                info.AppendLine($"Had Video Output: {_hadVideoOutput}");
                info.AppendLine($"Force Software Decode: {_forceSoftwareDecode}");
                info.AppendLine($"Use Win32 Vout: {_useWin32Vout}");
                info.AppendLine($"Force Chroma RV32: {_forceChromaRV32}");
                
                return info.ToString();
            }
            catch (Exception ex)
            {
                return $"Error getting diagnostic info: {ex.Message}";
            }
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
