#if WINDOWS
using Microsoft.Maui.Handlers;
using VidLingo.Controls;
using LibVLCSharp.Shared;
using System.Diagnostics;
using Microsoft.Maui.Platform;
using Microsoft.UI.Xaml;
using MauiApplication = Microsoft.Maui.Controls.Application;
using WindowsGrid = Microsoft.UI.Xaml.Controls.Grid;
using Windows.Graphics.DirectX.Direct3D11;
using Microsoft.UI.Xaml.Controls;
using UI = Microsoft.UI.Xaml;
using Maui = Microsoft.Maui.Graphics;
using System.ComponentModel;

namespace VidLingo.Handlers
{
    public partial class MediaViewerHandler : ViewHandler<MediaViewer, Microsoft.UI.Xaml.FrameworkElement>
    {
        protected LibVLC _libVLC;
        protected LibVLCSharp.Shared.MediaPlayer _mediaPlayer;
        protected IDispatcherTimer _positionTimer;
        private LibVLCSharp.Platforms.Windows.VideoView _videoView;
        private WindowsGrid _containerGrid;

        public static IPropertyMapper<MediaViewer, MediaViewerHandler> PropertyMapper = new PropertyMapper<MediaViewer, MediaViewerHandler>(ViewHandler.ViewMapper)
        {
            [nameof(MediaViewer.VideoUrl)] = MapVideoUrl,
            [nameof(MediaViewer.Source)] = MapSource,
        };

        public static CommandMapper<MediaViewer, MediaViewerHandler> CommandMapper = new(ViewCommandMapper)
        {
            // You can add command mappings here if needed
        };

        public MediaViewerHandler() : base(PropertyMapper, CommandMapper)
        {
        }

        protected override FrameworkElement CreatePlatformView()
        {
            try
            {
                Core.Initialize();

                _libVLC = new LibVLC();
                _mediaPlayer = new MediaPlayer(_libVLC);

                // Create a container grid that will host the video view
                _containerGrid = new WindowsGrid
                {
                    HorizontalAlignment = UI.HorizontalAlignment.Stretch,
                    VerticalAlignment = UI.VerticalAlignment.Stretch
                };

                // Create a VideoView control to display the video
                _videoView = new LibVLCSharp.Platforms.Windows.VideoView
                {
                    HorizontalAlignment = UI.HorizontalAlignment.Stretch,
                    VerticalAlignment = UI.VerticalAlignment.Stretch
                };

                // Add the video view to the container
                _containerGrid.Children.Add(_videoView);

                // Assign the media player to the video view
                _videoView.MediaPlayer = _mediaPlayer;

                // Setup timers and events
                SetupPositionTimer();
                SetupMediaPlayerEvents();
                ConnectVirtualViewEvents();

                return _containerGrid;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error initializing MediaViewer: {ex}");
                return new WindowsGrid();
            }
        }

        public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
        {
            var size = base.GetDesiredSize(widthConstraint, heightConstraint);

            // If the VirtualView has specific size requests, honor them
            if (VirtualView != null)
            {
                var width = VirtualView.WidthRequest >= 0 ? VirtualView.WidthRequest : size.Width;
                var height = VirtualView.HeightRequest >= 0 ? VirtualView.HeightRequest : size.Height;
                return new Size(width, height);
            }

            return size;
        }

        protected override void ConnectHandler(FrameworkElement platformView)
        {
            base.ConnectHandler(platformView);

            // Apply layout constraints immediately when connected
            UpdateVideoViewSize();
        }

        private void UpdateVideoViewSize()
        {
            if (_containerGrid == null || _videoView == null || VirtualView == null)
                return;

            // Apply any explicit dimensions from the VirtualView
            if (VirtualView.WidthRequest >= 0)
            {
                _containerGrid.Width = VirtualView.WidthRequest;
            }

            if (VirtualView.HeightRequest >= 0)
            {
                _containerGrid.Height = VirtualView.HeightRequest;
            }

            // Make the video view fill the container
            _videoView.Width = _containerGrid.Width;
            _videoView.Height = _containerGrid.Height;
        }

        protected void SetupPositionTimer()
        {
            _positionTimer = MauiApplication.Current.Dispatcher.CreateTimer();
            _positionTimer.Interval = TimeSpan.FromMilliseconds(500);
            _positionTimer.Tick += (s, e) =>
            {
                if (_mediaPlayer?.IsPlaying == true)
                {
                    var position = TimeSpan.FromMilliseconds(_mediaPlayer.Time);
                    VirtualView.UpdatePosition(position);
                    VirtualView.UpdateSubtitles(position);
                }
            };
            _positionTimer.Start();
        }

        protected void SetupMediaPlayerEvents()
        {
            if (_mediaPlayer == null) return;

            _mediaPlayer.LengthChanged += (s, e) =>
            {
                VirtualView.Duration = TimeSpan.FromMilliseconds(e.Length);
            };

            _mediaPlayer.Playing += (s, e) =>
            {
                VirtualView.CurrentState = MediaElementState.Playing;
            };

            _mediaPlayer.Paused += (s, e) =>
            {
                VirtualView.CurrentState = MediaElementState.Paused;
            };

            _mediaPlayer.Stopped += (s, e) =>
            {
                VirtualView.CurrentState = MediaElementState.Stopped;
            };

            _mediaPlayer.EndReached += (s, e) =>
            {
                VirtualView.CurrentState = MediaElementState.Stopped;
                // Reset position to beginning
                MauiApplication.Current.Dispatcher.Dispatch(() =>
                {
                    _mediaPlayer.Position = 0;
                    VirtualView.UpdatePosition(TimeSpan.Zero);
                });
            };

            _mediaPlayer.EncounteredError += (s, e) =>
            {
                VirtualView.CurrentState = MediaElementState.Failed;
            };
        }

        protected void ConnectVirtualViewEvents()
        {
            if (_mediaPlayer == null) return;

            VirtualView.PauseRequested += () =>
            {
                if (_mediaPlayer.CanPause)
                    _mediaPlayer.Pause();
            };

            VirtualView.PlayRequested += () =>
            {
                if (_mediaPlayer.Media != null)
                    _mediaPlayer.Play();
            };

            VirtualView.SeekRequested += (position) =>
            {
                if (_mediaPlayer != null && _mediaPlayer.IsSeekable)
                    _mediaPlayer.Time = (long)position.TotalMilliseconds;
            };
        }

        protected override void DisconnectHandler(Microsoft.UI.Xaml.FrameworkElement platformView)
        {
            if (_positionTimer != null)
            {
                _positionTimer.Stop();
                _positionTimer = null;
            }

            if (_mediaPlayer != null)
            {
                _mediaPlayer.Stop();
                _mediaPlayer.Dispose();
                _mediaPlayer = null;
            }

            if (_libVLC != null)
            {
                _libVLC.Dispose();
                _libVLC = null;
            }

            if (_videoView != null)
            {
                _videoView.MediaPlayer = null;
                _videoView = null;
            }

            base.DisconnectHandler(platformView);
        }

        public static void MapVideoUrl(MediaViewerHandler handler, MediaViewer viewer)
        {
            if (handler._mediaPlayer != null && !string.IsNullOrEmpty(viewer.VideoUrl))
            {
                try
                {
                    // Stop any current playback
                    if (handler._mediaPlayer.IsPlaying)
                        handler._mediaPlayer.Stop();

                    var uri = new Uri(viewer.VideoUrl);
                    handler._mediaPlayer.Media = new Media(handler._libVLC, uri);

                    // Auto-play if needed
                    handler._mediaPlayer.Play();

                    // Force update the size when a new video is loaded
                    handler.UpdateVideoViewSize();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error loading video URL: {ex.Message}");
                }
            }
        }

        public static void MapSource(MediaViewerHandler handler, MediaViewer viewer)
        {
            if (handler._mediaPlayer == null)
                return;

            try
            {
                if (viewer.Source != null)
                {
                    // Stop any current playback
                    if (handler._mediaPlayer.IsPlaying)
                        handler._mediaPlayer.Stop();

                    if (viewer.Source is string path)
                    {
                        if (Uri.TryCreate(path, UriKind.Absolute, out var uri) &&
                            (uri.Scheme == "http" || uri.Scheme == "https"))
                        {
                            handler._mediaPlayer.Media = new Media(handler._libVLC, uri);
                        }
                        else
                        {
                            handler._mediaPlayer.Media = new Media(handler._libVLC, path);
                        }
                    }
                    else if (viewer.Source is Uri uri)
                    {
                        handler._mediaPlayer.Media = new Media(handler._libVLC, uri);
                    }
                    else if (viewer.Source is FileMediaSource fileSource && !string.IsNullOrEmpty(fileSource.Path))
                    {
                        handler._mediaPlayer.Media = new Media(handler._libVLC, fileSource.Path);
                    }

                    // Auto-play
                    handler._mediaPlayer.Play();

                    // Force update the size when a new video is loaded
                    handler.UpdateVideoViewSize();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading media source: {ex.Message}");
            }
        }

    }

    public class FileMediaSource
    {
        public string Path { get; set; }
    }
}
#endif