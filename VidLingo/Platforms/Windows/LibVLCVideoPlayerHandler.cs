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
        private SwapChainPanel? _swapChainPanel;

        protected override ContentPanel CreatePlatformView()
        {
            Logger.LogInfo("🎬 Creating Windows LibVLC video surface");
            
            var contentPanel = new ContentPanel();
            
            if (VirtualView is LibVLCVideoPlayer libVLCPlayer)
            {
                // Use SwapChainPanel for better video rendering support
                // SwapChainPanel is specifically designed for DirectX content like video
                // Note: SwapChainPanel does not support Background property
                _swapChainPanel = new SwapChainPanel();
                
                contentPanel.Children.Add(_swapChainPanel);
                
                // Store reference for video rendering
                contentPanel.Tag = new Tuple<LibVLCVideoPlayer, SwapChainPanel>(libVLCPlayer, _swapChainPanel);
                
                Logger.LogInfo("✅ Windows video surface (SwapChainPanel) created for LibVLC");
            }
            
            return contentPanel;
        }

        protected override void ConnectHandler(ContentPanel platformView)
        {
            base.ConnectHandler(platformView);
            
            if (platformView.Tag is Tuple<LibVLCVideoPlayer, SwapChainPanel> tuple)
            {
                var libVLCPlayer = tuple.Item1;
                var swapChainPanel = tuple.Item2;
                
                Logger.LogInfo("🎬 Connected LibVLC handler to Windows surface");
                
                // Get the native window handle for video rendering
                try
                {
                    // Wait for the control to be loaded and get its native pointer
                    swapChainPanel.Loaded += (s, e) =>
                    {
                        try
                        {
                            // Get the native ISwapChainPanelNative interface pointer
                            var swapChainPanelNative = swapChainPanel.As<ISwapChainPanelNative>();
                            
                            if (swapChainPanelNative != null)
                            {
                                // Get the underlying HWND from the swap chain panel
                                var hwnd = GetSwapChainPanelHwnd(swapChainPanel);
                                
                                if (hwnd != IntPtr.Zero)
                                {
                                    Logger.LogInfo($"✅ Got SwapChainPanel HWND: 0x{hwnd:X}");
                                    libVLCPlayer.SetWindowHandle(hwnd);
                                }
                                else
                                {
                                    Logger.LogInfo("⚠️ SwapChainPanel HWND is zero, using main window instead");
                                    UseMainWindowHwnd(libVLCPlayer, swapChainPanel);
                                }
                            }
                            else
                            {
                                Logger.LogInfo("⚠️ Could not get ISwapChainPanelNative, using main window");
                                UseMainWindowHwnd(libVLCPlayer, swapChainPanel);
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.LogError($"❌ Error getting SwapChainPanel handle: {ex.Message}");
                            Logger.LogInfo("🔄 Falling back to main window HWND");
                            UseMainWindowHwnd(libVLCPlayer, swapChainPanel);
                        }
                    };
                }
                catch (Exception ex)
                {
                    Logger.LogError($"❌ Failed to setup video surface: {ex.Message}");
                }
            }
        }

        private void UseMainWindowHwnd(LibVLCVideoPlayer libVLCPlayer, FrameworkElement element)
        {
            try
            {
                // Get the main application window
                Microsoft.UI.Xaml.Window? window = null;
                
                // Try to get window from XamlRoot
                if (element.XamlRoot?.Content != null)
                {
                    // XamlRoot.Content is a UIElement, we need to find the Window
                    // In MAUI, we can get the window through the app
                }
                
                // Get from MAUI Application
                if (window == null && Microsoft.Maui.Controls.Application.Current?.Windows?.Count > 0)
                {
                    var mauiWindow = Microsoft.Maui.Controls.Application.Current.Windows[0];
                    window = mauiWindow?.Handler?.PlatformView as Microsoft.UI.Xaml.Window;
                }

                if (window != null)
                {
                    var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
                    if (hwnd != IntPtr.Zero)
                    {
                        Logger.LogInfo($"✅ Using main window HWND: 0x{hwnd:X}");
                        libVLCPlayer.SetWindowHandle(hwnd);
                    }
                    else
                    {
                        Logger.LogError("❌ Main window HWND is zero");
                    }
                }
                else
                {
                    Logger.LogError("❌ Could not find main window");
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"❌ Error getting main window HWND: {ex.Message}");
            }
        }

        private IntPtr GetSwapChainPanelHwnd(SwapChainPanel panel)
        {
            try
            {
                // SwapChainPanel doesn't have a direct HWND
                // We need to use the main window's HWND instead
                // Return IntPtr.Zero to trigger main window fallback
                return IntPtr.Zero;
            }
            catch
            {
                // Ignore errors and fall through to return zero
            }
            
            return IntPtr.Zero;
        }

        [ComImport]
        [Guid("63aad0b8-7c24-40ff-85a8-640d944cc325")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISwapChainPanelNative
        {
            IntPtr SetSwapChain(IntPtr swapChain);
        }
    }
}
