using LibVLCSharp.Shared;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using VidLingo.Controls;
using VidLingo.Classes;
using System;
using System.Runtime.InteropServices;
using WinRT;
using Windows.UI.Core;

namespace VidLingo.Platforms.Windows
{
    public class LibVLCVideoPlayerHandler : ContentViewHandler
    {
        private Microsoft.UI.Xaml.Controls.Border? _videoBorder;
        private IntPtr _hwnd = IntPtr.Zero;

        protected override ContentPanel CreatePlatformView()
        {
            Logger.LogInfo("🎬 Creating Windows LibVLC video surface with embedded HWND");
            
            var contentPanel = new ContentPanel();
            
            if (VirtualView is LibVLCVideoPlayer libVLCPlayer)
            {
                // Create a native Border control that will have its own HWND
                // This ensures VLC renders inside our control, not in a separate window
                _videoBorder = new Microsoft.UI.Xaml.Controls.Border
                {
                    Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                        Microsoft.UI.Colors.Black
                    ),
                    HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Stretch,
                    VerticalAlignment = Microsoft.UI.Xaml.VerticalAlignment.Stretch
                };
                
                contentPanel.Children.Add(_videoBorder);
                
                // Store reference for video rendering
                contentPanel.Tag = new Tuple<LibVLCVideoPlayer, Microsoft.UI.Xaml.Controls.Border>(libVLCPlayer, _videoBorder);
                
                Logger.LogInfo("✅ Windows video surface (Border) created for LibVLC");
            }
            
            return contentPanel;
        }

        protected override void ConnectHandler(ContentPanel platformView)
        {
            base.ConnectHandler(platformView);
            
            if (platformView.Tag is Tuple<LibVLCVideoPlayer, Microsoft.UI.Xaml.Controls.Border> tuple)
            {
                var libVLCPlayer = tuple.Item1;
                var videoBorder = tuple.Item2;
                
                Logger.LogInfo("🎬 Connected LibVLC handler to Windows surface");
                
                // Get the native window handle for video rendering
                try
                {
                    // Wait for the control to be loaded and get its native handle
                    videoBorder.Loaded += (s, e) =>
                    {
                        try
                        {
                            // Method 1: Try to get the ContentPanel's HWND (most reliable)
                            _hwnd = GetHwndFromContentPanel(platformView);
                            
                            if (_hwnd != IntPtr.Zero)
                            {
                                Logger.LogInfo($"✅ Got ContentPanel HWND: 0x{_hwnd:X}");
                                libVLCPlayer.SetWindowHandle(_hwnd);
                            }
                            else
                            {
                                Logger.LogInfo("⚠️ ContentPanel HWND is zero, trying main window");
                                // Method 2: Fallback to main window HWND
                                _hwnd = GetMainWindowHwnd(videoBorder);
                                
                                if (_hwnd != IntPtr.Zero)
                                {
                                    Logger.LogInfo($"✅ Using main window HWND: 0x{_hwnd:X}");
                                    libVLCPlayer.SetWindowHandle(_hwnd);
                                }
                                else
                                {
                                    Logger.LogError("❌ Could not get any valid HWND");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.LogError($"❌ Error getting window handle: {ex.Message}");
                        }
                    };
                }
                catch (Exception ex)
                {
                    Logger.LogError($"❌ Failed to setup video surface: {ex.Message}");
                }
            }
        }

        private IntPtr GetHwndFromContentPanel(ContentPanel contentPanel)
        {
            try
            {
                // ContentPanel is a Panel which is a FrameworkElement
                // Try to get its native HWND
                var nativeObject = contentPanel.As<IUnknownComObject>();
                if (nativeObject != null)
                {
                    // Get the compositor visual which contains the HWND info
                    var compositor = Microsoft.UI.Xaml.Media.CompositionTarget.GetCompositorForCurrentThread();
                    if (compositor != null)
                    {
                        // In WinUI 3, we can get the window from the XamlRoot
                        if (contentPanel.XamlRoot != null)
                        {
                            // Get the window that contains this XamlRoot
                            var window = GetWindowFromXamlRoot(contentPanel.XamlRoot);
                            if (window != null)
                            {
                                return WinRT.Interop.WindowNative.GetWindowHandle(window);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"⚠️ GetHwndFromContentPanel failed: {ex.Message}");
            }
            
            return IntPtr.Zero;
        }

        private Microsoft.UI.Xaml.Window? GetWindowFromXamlRoot(Microsoft.UI.Xaml.XamlRoot xamlRoot)
        {
            try
            {
                // In MAUI with WinUI 3, get the window from the application
                if (Microsoft.Maui.Controls.Application.Current?.Windows?.Count > 0)
                {
                    var mauiWindow = Microsoft.Maui.Controls.Application.Current.Windows[0];
                    return mauiWindow?.Handler?.PlatformView as Microsoft.UI.Xaml.Window;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"⚠️ GetWindowFromXamlRoot failed: {ex.Message}");
            }
            
            return null;
        }

        private IntPtr GetMainWindowHwnd(FrameworkElement element)
        {
            try
            {
                // Get the main application window
                Microsoft.UI.Xaml.Window? window = null;
                
                // Get from MAUI Application
                if (Microsoft.Maui.Controls.Application.Current?.Windows?.Count > 0)
                {
                    var mauiWindow = Microsoft.Maui.Controls.Application.Current.Windows[0];
                    window = mauiWindow?.Handler?.PlatformView as Microsoft.UI.Xaml.Window;
                }

                if (window != null)
                {
                    return WinRT.Interop.WindowNative.GetWindowHandle(window);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error getting main window HWND: {ex.Message}");
            }
            
            return IntPtr.Zero;
        }

        [ComImport]
        [Guid("00000000-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IUnknownComObject
        {
        }
    }
}
