#if WINDOWS
using Microsoft.Maui.Handlers;
using VidLingo.Controls;
using LibVLCSharp.Shared;
using System.Diagnostics;
using Microsoft.Maui.Platform;
using Microsoft.UI.Xaml;
using MauiApplication = Microsoft.Maui.Controls.Application;
using WindowsGrid = Microsoft.UI.Xaml.Controls.Grid;

namespace VidLingo.Handlers
{
    public partial class MediaViewerHandler : ViewHandler<MediaViewer, Microsoft.UI.Xaml.FrameworkElement>
    {
        protected LibVLC _libVLC;
        protected LibVLCSharp.Shared.MediaPlayer _mediaPlayer;
        protected IDispatcherTimer _positionTimer;
        private Microsoft.UI.Xaml.FrameworkElement _platformView;

        public static IPropertyMapper<MediaViewer, MediaViewerHandler> PropertyMapper = new PropertyMapper<MediaViewer, MediaViewerHandler>(ViewHandler.ViewMapper)
        {
            [nameof(MediaViewer.VideoUrl)] = MapVideoUrl,
            [nameof(MediaViewer.Source)] = MapSource,
            [nameof(MediaViewer.Play)] = MapPlay,
            [nameof(MediaViewer.Pause)] = MapPause,
            [nameof(MediaViewer.SeekTo)] = MapSeekTo,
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

                // گرفتن هندل پنجره ویندوز
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.Current.Windows[0].Handler.PlatformView);

                // اتصال MediaPlayer به همان هندل
                _mediaPlayer.Hwnd = hwnd;

                // تایمر و eventها
                SetupPositionTimer();
                SetupMediaPlayerEvents();
                ConnectVirtualViewEvents();

                // نمایش چیزی لازم نیست چون مستقیماً روی پنجره رسم می‌شه
                return new Microsoft.UI.Xaml.Controls.Grid(); // یا یک Grid خالی
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error initializing MediaViewer: {ex}");
                return new Microsoft.UI.Xaml.Controls.Grid();
            }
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

            // سایر eventها را اینجا میتونی اضافه کنی
        }

        protected void ConnectVirtualViewEvents()
        {
            if (_mediaPlayer == null) return;

            VirtualView.PauseRequested += () => _mediaPlayer?.Pause();
            VirtualView.PlayRequested += () => _mediaPlayer?.Play();
            VirtualView.SeekRequested += (position) =>
            {
                if (_mediaPlayer != null)
                    _mediaPlayer.Time = (long)position.TotalMilliseconds;
            };
        }

        protected override void DisconnectHandler(Microsoft.UI.Xaml.FrameworkElement platformView)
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
            if (handler._mediaPlayer != null && handler.PlatformView != null && !string.IsNullOrEmpty(viewer.VideoUrl))
            {
                handler._mediaPlayer.Media = new Media(handler._libVLC, new Uri(viewer.VideoUrl));
            }
        }

        public static void MapSource(MediaViewerHandler handler, MediaViewer viewer)
        {
            if (handler._mediaPlayer == null || handler.PlatformView == null)
                return;

            if (viewer.Source != null)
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
            if (viewer.SeekPosition.HasValue && handler._mediaPlayer != null)
            {
                handler._mediaPlayer.Time = (long)viewer.SeekPosition.Value.TotalMilliseconds;
            }
        }
    }

    public class FileMediaSource
    {
        public string Path { get; set; }
    }
}
#endif
