using LibVLCSharp.Shared;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;
using VidLingo.Controls;
using VidLingo.Classes;

namespace VidLingo.Platforms.Windows
{
    public class LibVLCVideoPlayerHandler : ViewHandler<LibVLCVideoPlayer, MediaPlayerElement>
    {
        private LibVLC? _libVLC;
        private MediaPlayer? _mediaPlayer;
        private Media? _currentMedia;

        public static void Map(IPropertyMapper<LibVLCVideoPlayer, LibVLCVideoPlayerHandler> mapper)
        {
            mapper.Add(nameof(LibVLCVideoPlayer.VideoSource), MapVideoSource);
            mapper.Add(nameof(LibVLCVideoPlayer.Volume), MapVolume);
            mapper.Add(nameof(LibVLCVideoPlayer.Position), MapPosition);
        }

        protected override MediaPlayerElement CreatePlatformView()
        {
            try
            {
                // Initialize LibVLC
                Core.Initialize();
                _libVLC = new LibVLC();
                _mediaPlayer = new MediaPlayer(_libVLC);

                // Create MediaPlayerElement for WinUI
                var mediaPlayerElement = new MediaPlayerElement();
                
                // We'll use a custom integration approach since there's no direct LibVLCSharp.WinUI
                // Subscribe to events
                SetupEventHandlers();

                DebugHelper.LogVideoInfo("LibVLC MediaPlayerElement created successfully");
                return mediaPlayerElement;
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Error creating LibVLC MediaPlayerElement: {ex.Message}", ex);
                throw;
            }
        }

        protected override void ConnectHandler(VideoView platformView)
        {
            base.ConnectHandler(platformView);

            if (VirtualView != null)
            {
                VirtualView.VideoSourceChanged += OnVideoSourceChanged;
                VirtualView.VolumeChanged += OnVolumeChanged;
                VirtualView.PlayRequested += OnPlayRequested;
                VirtualView.PauseRequested += OnPauseRequested;
                VirtualView.StopRequested += OnStopRequested;
                VirtualView.PositionChangeRequested += OnPositionChangeRequested;
            }
        }

        protected override void DisconnectHandler(VideoView platformView)
        {
            if (VirtualView != null)
            {
                VirtualView.VideoSourceChanged -= OnVideoSourceChanged;
                VirtualView.VolumeChanged -= OnVolumeChanged;
                VirtualView.PlayRequested -= OnPlayRequested;
                VirtualView.PauseRequested -= OnPauseRequested;
                VirtualView.StopRequested -= OnStopRequested;
                VirtualView.PositionChangeRequested -= OnPositionChangeRequested;
            }

            CleanupMediaPlayer();
            base.DisconnectHandler(platformView);
        }

        private void SetupEventHandlers()
        {
            if (_mediaPlayer == null) return;

            _mediaPlayer.Playing += (sender, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    VirtualView?.OnPlaybackStarted();
                    DebugHelper.LogVideoInfo("Playback started");
                });
            };

            _mediaPlayer.Paused += (sender, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    VirtualView?.OnPlaybackPaused();
                    DebugHelper.LogVideoInfo("Playback paused");
                });
            };

            _mediaPlayer.Stopped += (sender, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    VirtualView?.OnPlaybackStopped();
                    DebugHelper.LogVideoInfo("Playback stopped");
                });
            };

            _mediaPlayer.EndReached += (sender, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    VirtualView?.OnPlaybackEnded();
                    DebugHelper.LogVideoInfo("Playback ended");
                });
            };

            _mediaPlayer.EncounteredError += (sender, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    var error = "خطا در پخش ویدیو";
                    VirtualView?.OnErrorOccurred(error);
                    DebugHelper.LogError($"LibVLC error: {error}");
                });
            };

            _mediaPlayer.PositionChanged += (sender, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    VirtualView?.OnPositionChanged(e.Position);
                });
            };

            _mediaPlayer.LengthChanged += (sender, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    var duration = TimeSpan.FromMilliseconds(e.Length);
                    VirtualView?.OnDurationChanged(duration);
                    DebugHelper.LogVideoInfo($"Duration changed: {duration}");
                });
            };
        }

        private void OnVideoSourceChanged(object? sender, string videoSource)
        {
            LoadVideo(videoSource);
        }

        private void OnVolumeChanged(object? sender, int volume)
        {
            if (_mediaPlayer != null)
            {
                _mediaPlayer.Volume = volume;
            }
        }

        private void OnPlayRequested(object? sender, EventArgs e)
        {
            _mediaPlayer?.Play();
        }

        private void OnPauseRequested(object? sender, EventArgs e)
        {
            _mediaPlayer?.Pause();
        }

        private void OnStopRequested(object? sender, EventArgs e)
        {
            _mediaPlayer?.Stop();
        }

        private void OnPositionChangeRequested(object? sender, double position)
        {
            if (_mediaPlayer != null)
            {
                _mediaPlayer.Position = (float)position;
            }
        }

        private void LoadVideo(string videoSource)
        {
            try
            {
                if (string.IsNullOrEmpty(videoSource) || _mediaPlayer == null || _libVLC == null)
                    return;

                // Stop current playback
                _mediaPlayer.Stop();
                _currentMedia?.Dispose();

                // Validate file exists
                if (!File.Exists(videoSource))
                {
                    VirtualView?.OnErrorOccurred($"فایل پیدا نشد: {videoSource}");
                    return;
                }

                // Create new media
                _currentMedia = new Media(_libVLC, new Uri(videoSource));
                _mediaPlayer.Media = _currentMedia;

                // Set initial volume
                _mediaPlayer.Volume = VirtualView?.Volume ?? 50;

                VirtualView?.OnVideoLoaded();
                DebugHelper.LogVideoInfo($"Video loaded: {videoSource}");

                // Auto-play if needed
                if (VirtualView?.IsPlaying == true)
                {
                    _mediaPlayer.Play();
                }
            }
            catch (Exception ex)
            {
                var error = $"خطا در بارگذاری ویدیو: {ex.Message}";
                VirtualView?.OnErrorOccurred(error);
                DebugHelper.LogError($"Error loading video: {ex.Message}", ex);
            }
        }

        private void CleanupMediaPlayer()
        {
            try
            {
                _mediaPlayer?.Stop();
                _currentMedia?.Dispose();
                _mediaPlayer?.Dispose();
                _libVLC?.Dispose();
            }
            catch (Exception ex)
            {
                DebugHelper.LogError($"Error during cleanup: {ex.Message}", ex);
            }
        }

        public static void MapVideoSource(LibVLCVideoPlayerHandler handler, LibVLCVideoPlayer view)
        {
            handler.LoadVideo(view.VideoSource);
        }

        public static void MapVolume(LibVLCVideoPlayerHandler handler, LibVLCVideoPlayer view)
        {
            if (handler._mediaPlayer != null)
            {
                handler._mediaPlayer.Volume = view.Volume;
            }
        }

        public static void MapPosition(LibVLCVideoPlayerHandler handler, LibVLCVideoPlayer view)
        {
            if (handler._mediaPlayer != null)
            {
                handler._mediaPlayer.Position = (float)view.Position;
            }
        }
    }
}
