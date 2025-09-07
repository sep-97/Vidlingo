using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml.Controls;
using VidLingo.Controls;
using WinUIGrid = Microsoft.UI.Xaml.Controls.Grid;
using System.Diagnostics;

namespace VidLingo.Handlers
{
    public partial class MediaViewerHandler : ViewHandler<MediaViewer, WinUIGrid>
    {
        private WinUIGrid _platformView;
        private FFmpegMediaView _ffmpegView;

        public MediaViewerHandler() : base(PropertyMapper)
        {
        }

        public static PropertyMapper<MediaViewer, MediaViewerHandler> PropertyMapper =
            new PropertyMapper<MediaViewer, MediaViewerHandler>(ViewHandler.ViewMapper)
            {
                [nameof(MediaViewer.VideoUrl)] = MapVideoUrl,
                [nameof(MediaViewer.Source)] = MapSource,
            };

        protected override WinUIGrid CreatePlatformView()
        {
            _platformView = new WinUIGrid();
            
            // Create FFmpegMediaView as child
            _ffmpegView = new FFmpegMediaView();
            
            // Subscribe to events
            if (VirtualView != null)
            {
                VirtualView.PlayRequested += OnPlayRequested;
                VirtualView.PauseRequested += OnPauseRequested;
                VirtualView.SeekRequested += OnSeekRequested;
            }

            // For now, just add a simple placeholder
            var textBlock = new Microsoft.UI.Xaml.Controls.TextBlock
            {
                Text = "VidLingo Media Player",
                HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Center,
                VerticalAlignment = Microsoft.UI.Xaml.VerticalAlignment.Center
            };
            _platformView.Children.Add(textBlock);

            Debug.WriteLine("MediaViewer platform view created");
            return _platformView;
        }

        protected override void ConnectHandler(WinUIGrid platformView)
        {
            base.ConnectHandler(platformView);
            Debug.WriteLine("MediaViewerHandler connected");
        }

        protected override void DisconnectHandler(WinUIGrid platformView)
        {
            // Unsubscribe from events
            if (VirtualView != null)
            {
                VirtualView.PlayRequested -= OnPlayRequested;
                VirtualView.PauseRequested -= OnPauseRequested;
                VirtualView.SeekRequested -= OnSeekRequested;
            }

            // Clean up
            if (_platformView != null)
            {
                _platformView.Children.Clear();
                _platformView = null;
            }

            _ffmpegView = null;

            base.DisconnectHandler(platformView);
            Debug.WriteLine("MediaViewerHandler disconnected");
        }

        public static void MapVideoUrl(MediaViewerHandler handler, MediaViewer view)
        {
            if (handler?._ffmpegView == null || string.IsNullOrEmpty(view.VideoUrl)) 
                return;

            Debug.WriteLine($"MapVideoUrl called with: {view.VideoUrl}");
            handler._ffmpegView.Source = view.VideoUrl;
        }

        public static void MapSource(MediaViewerHandler handler, MediaViewer view)
        {
            if (handler?._ffmpegView == null || view.Source == null) 
                return;

            Debug.WriteLine($"MapSource called with: {view.Source}");
            handler._ffmpegView.Source = view.Source.ToString();
        }

        private void OnPlayRequested()
        {
            Debug.WriteLine("Play requested");
            _ffmpegView?.Play();
        }

        private void OnPauseRequested()
        {
            Debug.WriteLine("Pause requested");
            _ffmpegView?.Pause();
        }

        private void OnSeekRequested(TimeSpan position)
        {
            Debug.WriteLine($"Seek requested to: {position}");
            _ffmpegView?.Seek(position);
        }
    }
}
