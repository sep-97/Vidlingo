using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml.Controls;
using VidLingo.Controls;
using WinUIGrid = Microsoft.UI.Xaml.Controls.Grid;
using System.Diagnostics;
using Microsoft.UI.Xaml;

namespace VidLingo.Handlers
{
    public partial class MediaViewerHandler : ViewHandler<MediaViewer, WinUIGrid>
    {
        private WinUIGrid? _platformView;
        private FFmpegMediaView? _ffmpegView;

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
            
            // Subscribe to MediaViewer events
            if (VirtualView != null)
            {
                VirtualView.PlayRequested += OnPlayRequested;
                VirtualView.PauseRequested += OnPauseRequested;
                VirtualView.SeekRequested += OnSeekRequested;
            }

            // Subscribe to FFmpegMediaView events to forward to MediaViewer
            if (_ffmpegView != null)
            {
                _ffmpegView.PositionUpdated += OnPositionUpdated;
                _ffmpegView.DurationUpdated += OnDurationUpdated;
                _ffmpegView.ErrorOccurred += OnErrorOccurred;
                _ffmpegView.PlaybackStarted += OnPlaybackStarted;
                _ffmpegView.PlaybackPaused += OnPlaybackPaused;
                _ffmpegView.PlaybackStopped += OnPlaybackStopped;
                _ffmpegView.PlaybackEnded += OnPlaybackEnded;
            }

            // Add the FFmpegMediaView's platform image to our grid
            if (_ffmpegView?.PlatformImage != null)
            {
                _platformView.Children.Add(_ffmpegView.PlatformImage);
                Debug.WriteLine("Added FFmpegMediaView PlatformImage to MediaViewer");
            }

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
            // Unsubscribe from MediaViewer events
            if (VirtualView != null)
            {
                VirtualView.PlayRequested -= OnPlayRequested;
                VirtualView.PauseRequested -= OnPauseRequested;
                VirtualView.SeekRequested -= OnSeekRequested;
            }

            // Unsubscribe from FFmpegMediaView events
            if (_ffmpegView != null)
            {
                _ffmpegView.PositionUpdated -= OnPositionUpdated;
                _ffmpegView.DurationUpdated -= OnDurationUpdated;
                _ffmpegView.ErrorOccurred -= OnErrorOccurred;
                _ffmpegView.PlaybackStarted -= OnPlaybackStarted;
                _ffmpegView.PlaybackPaused -= OnPlaybackPaused;
                _ffmpegView.PlaybackStopped -= OnPlaybackStopped;
                _ffmpegView.PlaybackEnded -= OnPlaybackEnded;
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

        // Event handlers for MediaViewer -> FFmpegMediaView
        private void OnPlayRequested()
        {
            Debug.WriteLine("MediaViewerHandler: Play requested");
            _ffmpegView?.Play();
        }

        private void OnPauseRequested()
        {
            Debug.WriteLine("MediaViewerHandler: Pause requested");
            _ffmpegView?.Pause();
        }

        private void OnSeekRequested(TimeSpan position)
        {
            Debug.WriteLine($"MediaViewerHandler: Seek requested to: {position}");
            _ffmpegView?.Seek(position);
        }

        // Event handlers for FFmpegMediaView -> MediaViewer
        private void OnPositionUpdated(object? sender, TimeSpan position)
        {
            if (VirtualView != null)
            {
                VirtualView.UpdatePosition(position);
            }
        }

        private void OnDurationUpdated(object? sender, TimeSpan duration)
        {
            if (VirtualView != null)
            {
                VirtualView.Duration = duration;
            }
        }

        private void OnErrorOccurred(object? sender, string error)
        {
            Debug.WriteLine($"FFmpegMediaView Error: {error}");
            // Could show error in UI or handle it appropriately
        }

        private void OnPlaybackStarted(object? sender, EventArgs e)
        {
            Debug.WriteLine("Playback started");
        }

        private void OnPlaybackPaused(object? sender, EventArgs e)
        {
            Debug.WriteLine("Playback paused");
        }

        private void OnPlaybackStopped(object? sender, EventArgs e)
        {
            Debug.WriteLine("Playback stopped");
        }

        private void OnPlaybackEnded(object? sender, EventArgs e)
        {
            Debug.WriteLine("Playback ended");
        }
    }
}
