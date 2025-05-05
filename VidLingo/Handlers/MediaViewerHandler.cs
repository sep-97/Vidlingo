#if WINDOWS
using System;
using LibVLCSharp.Shared;
using LibVLCSharp.Platforms.Windows;    // VideoView lives here
using Microsoft.Maui.Handlers;
using VidLingo.Controls;
using Microsoft.UI.Xaml;               // RoutedEventArgs

namespace VidLingo.Handlers
{
    public partial class MediaViewerHandler : ViewHandler<MediaViewer, VideoView>
    {
        private LibVLC      _libVLC;
        private MediaPlayer _mediaPlayer;
        private string      _pendingSource;
        private bool        _isLoaded;

        public static IPropertyMapper<MediaViewer, MediaViewerHandler> PropertyMapper =
            new PropertyMapper<MediaViewer, MediaViewerHandler>(ViewMapper)
            {
                [nameof(MediaViewer.Source)]   = MapSource,
                [nameof(MediaViewer.VideoUrl)] = MapSource,
            };

        public MediaViewerHandler() : base(PropertyMapper, ViewCommandMapper) { }

        protected override VideoView CreatePlatformView()
        {
            // فقط VideoView بساز، بدون هیچ Grid
            var view = new VideoView
            {
                HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Stretch,
                VerticalAlignment   = Microsoft.UI.Xaml.VerticalAlignment.Stretch
            };

            // منتظر بمان تا control بارگذاری شود
            view.Loaded += OnLoaded;
            return view;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_isLoaded)
                return;

            _isLoaded = true;

            Core.Initialize();
            _libVLC      = new LibVLC();
            _mediaPlayer = new MediaPlayer(_libVLC);

            // الصاق MediaPlayer به VideoView
            PlatformView.MediaPlayer = _mediaPlayer;

            // تنظیم حجم ویدیو (اختیاری، اگر از WidthRequest/HeightRequest در XAML استفاده می‌کنید می‌توانید این را حذف کنید)
            if (VirtualView.WidthRequest  > 0) PlatformView.Width  = VirtualView.WidthRequest;
            if (VirtualView.HeightRequest > 0) PlatformView.Height = VirtualView.HeightRequest;

            // فقط رسانه را ست کن، پخش نکن
            if (!string.IsNullOrEmpty(_pendingSource))
            {
                var path = _pendingSource;
                var media = Uri.TryCreate(path, UriKind.Absolute, out var uri)
                    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                    ? new Media(_libVLC, uri)
                    : new Media(_libVLC, path);

                _mediaPlayer.Media = media;
                // ← اینجا _mediaPlayer.Play() را حذف کنید
            }

            // Hook کردن دستورات Play/Pause/Seek
            VirtualView.PlayRequested  += () => { if (_mediaPlayer.Media != null && !_mediaPlayer.IsPlaying) _mediaPlayer.Play(); };
            VirtualView.PauseRequested += () => { if (_mediaPlayer.CanPause) _mediaPlayer.Pause(); };
            VirtualView.SeekRequested  += pos => { if (_mediaPlayer.IsSeekable) _mediaPlayer.Time = (long)pos.TotalMilliseconds; };
        }


        protected override void DisconnectHandler(VideoView platformView)
        {
            platformView.Loaded -= OnLoaded;
            _mediaPlayer?.Stop();
            _mediaPlayer?.Dispose();
            _libVLC?.Dispose();
            base.DisconnectHandler(platformView);
        }

        public static void MapSource(MediaViewerHandler handler, MediaViewer viewer)
        {
            handler._pendingSource = viewer.Source?.ToString();
            if (handler._isLoaded)
                handler.PlayPath(handler._pendingSource);
        }
        private void PlayPath(string path)
        {
            if (_mediaPlayer.IsPlaying)
                _mediaPlayer.Stop();

            var media = Uri.TryCreate(path, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? new Media(_libVLC, uri)
                : new Media(_libVLC, path);

            _mediaPlayer.Media = media;
            // ← حذف کنید: _mediaPlayer.Play();
        }
    }
}
#endif
