using Microsoft.Maui.Handlers;
using Microsoft.Maui.Dispatching;
using VidLingo.Controls;
using LibVLCSharp.Shared;
using CommunityToolkit.Maui.Views;
using LibVLCSharp.MAUI;

namespace VidLingo.Handlers
{
    public partial class MediaViewerHandler : ElementHandler<MediaViewer, VideoView>
    {
        private LibVLC _libVLC;
        private LibVLCSharp.Shared.MediaPlayer _mediaPlayer;
        private IDispatcherTimer _positionTimer;

        public MediaViewerHandler() : base(PropertyMapper)
        {
        }

        public static IPropertyMapper<MediaViewer, MediaViewerHandler> PropertyMapper = new PropertyMapper<MediaViewer, MediaViewerHandler>(ElementHandler.ElementMapper)
        {
            [nameof(MediaViewer.VideoUrl)] = MapVideoUrl,
            [nameof(MediaViewer.Source)] = MapSource,
            [nameof(MediaViewer.Play)] = MapPlay,
            [nameof(MediaViewer.Pause)] = MapPause,
            [nameof(MediaViewer.SeekTo)] = MapSeekTo,
        };

        protected override VideoView CreatePlatformElement()
        {
            Core.Initialize();
            _libVLC = new LibVLC();
            _mediaPlayer = new LibVLCSharp.Shared.MediaPlayer(_libVLC);

            var videoView = new VideoView { MediaPlayer = _mediaPlayer };

            _positionTimer = Application.Current.Dispatcher.CreateTimer();
            _positionTimer.Interval = TimeSpan.FromMilliseconds(500);
            _positionTimer.Tick += (s, e) =>
            {
                if (_mediaPlayer.IsPlaying)
                {
                    var position = TimeSpan.FromMilliseconds(_mediaPlayer.Time);
                    VirtualView.UpdatePosition(position);
                    VirtualView.UpdateSubtitles(position);
                }
            };
            _positionTimer.Start();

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

            VirtualView.PauseRequested += () => _mediaPlayer.Pause();
            VirtualView.PlayRequested += () => _mediaPlayer.Play();
            VirtualView.SeekRequested += (position) => _mediaPlayer.Time = (long)position.TotalMilliseconds;

            return videoView;
        }

        protected override void DisconnectHandler(VideoView platformView)
        {
            _positionTimer?.Stop();
            _positionTimer = null;

            _mediaPlayer?.Stop();
            _mediaPlayer?.Dispose();
            _mediaPlayer = null;

            _libVLC?.Dispose();
            _libVLC = null;

            base.DisconnectHandler(platformView);
        }

        public static void MapVideoUrl(MediaViewerHandler handler, MediaViewer viewer)
        {
            if (handler.PlatformView != null && !string.IsNullOrEmpty(viewer.VideoUrl))
            {
                handler._mediaPlayer.Media = new Media(handler._libVLC, new Uri(viewer.VideoUrl));
            }
        }

        public static void MapSource(MediaViewerHandler handler, MediaViewer viewer)
        {
            if (handler.PlatformView != null && viewer.Source != null)
            {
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
            }
        }

        public static void MapPlay(MediaViewerHandler handler, MediaViewer viewer)
        {
            handler._mediaPlayer?.Play();
        }

        public static void MapPause(MediaViewerHandler handler, MediaViewer viewer)
        {
            handler._mediaPlayer?.Pause();
        }

        public static void MapSeekTo(MediaViewerHandler handler, MediaViewer viewer)
        {
            if (viewer.SeekPosition.HasValue)
            {
                handler._mediaPlayer.Time = (long)viewer.SeekPosition.Value.TotalMilliseconds;
            }
        }
    }
}
