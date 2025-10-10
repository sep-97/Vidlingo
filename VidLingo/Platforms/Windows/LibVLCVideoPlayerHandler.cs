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
                
                // Wait for the panel to be loaded
                _videoHostPanel.Loaded += async (s, e) =>
                {
                    try
                    {
                        // Small delay to ensure window is fully initialized
                        await System.Threading.Tasks.Task.Delay(100);
                        
                        // Get the main window HWND
                        var mainHwnd = GetMainWindowHwnd();
                        
                        if (mainHwnd != IntPtr.Zero)
                        {
                            Logger.LogInfo($"✅ Got main window HWND: 0x{mainHwnd:X}");
                            
                            // Create a child window for VLC rendering
                            _childHwnd = CreateChildWindow(mainHwnd);
                            
                            if (_childHwnd != IntPtr.Zero)
                            {
                                Logger.LogInfo($"✅ Created child window HWND: 0x{_childHwnd:X}");
                                libVLCPlayer.SetWindowHandle(_childHwnd);
                            }
                            else
                            {
                                Logger.LogError("❌ Failed to create child window");
                            }
                        }
                        else
                        {
                            Logger.LogError("❌ Could not get main window HWND");
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError($"❌ Error setting up video window: {ex.Message}");
                    }
                };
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

        private IntPtr CreateChildWindow(IntPtr parentHwnd)
        {
            try
            {
                // Create a child window for VLC to render into
                // This prevents VLC from creating its own top-level window
                const uint WS_CHILD = 0x40000000;
                const uint WS_VISIBLE = 0x10000000;
                const uint WS_CLIPCHILDREN = 0x02000000;
                const uint WS_CLIPSIBLINGS = 0x04000000;
                
                var childHwnd = CreateWindowEx(
                    0,                                          // Extended style
                    "Static",                                   // Class name
                    "VLC Video",                                // Window name
                    WS_CHILD | WS_VISIBLE | WS_CLIPCHILDREN | WS_CLIPSIBLINGS, // Style
                    0, 0, 1920, 1080,                          // Position and size (will be resized)
                    parentHwnd,                                 // Parent window
                    IntPtr.Zero,                                // Menu
                    IntPtr.Zero,                                // Instance
                    IntPtr.Zero                                 // Param
                );
                
                if (childHwnd != IntPtr.Zero)
                {
                    // Show the child window
                    ShowWindow(childHwnd, 5); // SW_SHOW = 5
                    UpdateWindow(childHwnd);
                }
                
                return childHwnd;
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error creating child window: {ex.Message}");
                return IntPtr.Zero;
            }
        }

        protected override void DisconnectHandler(ContentPanel platformView)
        {
            // Clean up child window
            if (_childHwnd != IntPtr.Zero)
            {
                DestroyWindow(_childHwnd);
                _childHwnd = IntPtr.Zero;
            }
            
            base.DisconnectHandler(platformView);
        }

        // Win32 API imports
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateWindowEx(
            uint dwExStyle,
            string lpClassName,
            string lpWindowName,
            uint dwStyle,
            int x, int y,
            int nWidth, int nHeight,
            IntPtr hWndParent,
            IntPtr hMenu,
            IntPtr hInstance,
            IntPtr lpParam);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool UpdateWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hWnd);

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
