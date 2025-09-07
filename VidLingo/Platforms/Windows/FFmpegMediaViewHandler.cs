using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using Microsoft.UI.Xaml.Controls;
using VidLingo.Controls;
using WinUIGrid = Microsoft.UI.Xaml.Controls.Grid; // برای جلوگیری از تداخل نام
using System.Diagnostics;

namespace VidLingo.Handlers
{
    public partial class FFmpegMediaViewHandler : ViewHandler<FFmpegMediaView, WinUIGrid>
    {
        private WinUIGrid _platformView;

        public FFmpegMediaViewHandler() : base(PropertyMapper)
        {
        }

        public static PropertyMapper<FFmpegMediaView, FFmpegMediaViewHandler> PropertyMapper =
            new PropertyMapper<FFmpegMediaView, FFmpegMediaViewHandler>(ViewHandler.ViewMapper)
            {
                [nameof(FFmpegMediaView.Source)] = MapSource,
            };

        protected override WinUIGrid CreatePlatformView()
        {
            _platformView = new WinUIGrid();

            // کنترل Image که در FFmpegMediaView تعریف شده را به Grid اضافه می‌کنیم
            if (VirtualView.PlatformImage != null)
            {
                _platformView.Children.Add(VirtualView.PlatformImage);
                Debug.WriteLine("Added PlatformImage to Grid");
            }
            else
            {
                Debug.WriteLine("Warning: PlatformImage is null");
            }

            return _platformView;
        }

        protected override void ConnectHandler(WinUIGrid platformView)
        {
            base.ConnectHandler(platformView);
            Debug.WriteLine("FFmpegMediaViewHandler connected");
        }

        protected override void DisconnectHandler(WinUIGrid platformView)
        {
            // پاکسازی منابع
            if (_platformView != null)
            {
                _platformView.Children.Clear();
                _platformView = null;
            }

            base.DisconnectHandler(platformView);
            Debug.WriteLine("FFmpegMediaViewHandler disconnected");
        }

        public static void MapSource(FFmpegMediaViewHandler handler, FFmpegMediaView view)
        {
            if (handler?.VirtualView == null) return;

            Debug.WriteLine($"MapSource called with: {view.Source}");

            // Source تغییر کرده - FFmpegMediaView خود این را handle می‌کند
            // چون OnSourceChanged در FFmpegMediaView وجود دارد
            if (!string.IsNullOrEmpty(view.Source))
            {
                Debug.WriteLine($"Source mapped: {view.Source}");
                // FFmpegMediaView.OnSourceChanged خودکار فراخوانی می‌شود
            }
        }
    }
}