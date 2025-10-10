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

namespace VidLingo.Platforms.Windows
{
    public class LibVLCVideoPlayerHandler : ContentViewHandler
    {
        private VideoHostPanel? _videoHostPanel;
        private IntPtr _childHwnd = IntPtr.Zero;

        protected override ContentPanel CreatePlatformView()
        {
            Logger.LogInfo("🎬 Creating Windows LibVLC video surface with child window");
            
            var contentPanel = new ContentPanel();
            
            if (VirtualView is LibVLCVideoPlayer libVLCPlayer)
            {
                // Create a custom panel that will host a child HWND for VLC
                _videoHostPanel = new VideoHostPanel
                {
                    Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                        Microsoft.UI.Colors.Black
                    ),
                    HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Stretch,
                    VerticalAlignment = Microsoft.UI.Xaml.VerticalAlignment.Stretch
                };
                
                contentPanel.Children.Add(_videoHostPanel);
                contentPanel.Tag = libVLCPlayer;
                
                Logger.LogInfo("✅ Windows video host panel created for LibVLC");
            }
            
            return contentPanel;
        }

        protected override void ConnectHandler(ContentPanel platformView)
        {
            base.ConnectHandler(platformView);
            
            if (platformView.Tag is LibVLCVideoPlayer libVLCPlayer && _videoHostPanel != null)
            {
                Logger.LogInfo("🎬 Connected LibVLC handler to Windows surface");
                
                // Set HWND immediately, not waiting for Loaded event
                // This is CRITICAL - HWND must be set BEFORE any video is loaded
                try
                {
                    // Get the main window HWND
                    var mainHwnd = GetMainWindowHwnd();
                    
                    if (mainHwnd != IntPtr.Zero)
                    {
                        Logger.LogInfo($"✅ Got main window HWND: 0x{mainHwnd:X}");
                        
                        // Use main window directly - no child window
                        // LibVLC with embedded-video should handle this correctly
                        Logger.LogInfo($"✅ Setting main window HWND to VLC player");
                        libVLCPlayer.SetWindowHandle(mainHwnd);
                    }
                    else
                    {
                        Logger.LogError("❌ Could not get main window HWND");
                        
                        // Retry after a short delay
                        _videoHostPanel.Loaded += async (s, e) =>
                        {
                            await System.Threading.Tasks.Task.Delay(50);
                            var retryHwnd = GetMainWindowHwnd();
                            if (retryHwnd != IntPtr.Zero)
                            {
                                Logger.LogInfo($"✅ Got main window HWND on retry: 0x{retryHwnd:X}");
                                libVLCPlayer.SetWindowHandle(retryHwnd);
                            }
                        };
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError($"❌ Error setting up video window: {ex.Message}");
                }
            }
        }

        private IntPtr GetMainWindowHwnd()
        {
            try
            {
                if (Microsoft.Maui.Controls.Application.Current?.Windows?.Count > 0)
                {
                    var mauiWindow = Microsoft.Maui.Controls.Application.Current.Windows[0];
                    var window = mauiWindow?.Handler?.PlatformView as Microsoft.UI.Xaml.Window;
                    
                    if (window != null)
                    {
                        return WinRT.Interop.WindowNative.GetWindowHandle(window);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error getting main window HWND: {ex.Message}");
            }
            
            return IntPtr.Zero;
        }

        // Custom panel class
        private class VideoHostPanel : Panel
        {
            public VideoHostPanel()
            {
                // Panel to host the video
            }
        }
    }
}
