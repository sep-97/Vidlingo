using LibVLCSharp.Shared;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using VidLingo.Controls;
using VidLingo.Classes;
using System;

namespace VidLingo.Platforms.Windows
{
    public class LibVLCVideoPlayerHandler : ContentViewHandler
    {
        protected override ContentPanel CreatePlatformView()
        {
            Logger.LogInfo("🎬 Creating Windows LibVLC video surface");
            
            var contentPanel = new ContentPanel();
            
            if (VirtualView is LibVLCVideoPlayer libVLCPlayer)
            {
                // Create a Canvas for video rendering
                var videoCanvas = new Canvas
                {
                    Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black)
                };
                
                contentPanel.Children.Add(videoCanvas);
                
                // Store reference for video rendering
                contentPanel.Tag = libVLCPlayer;
                
                Logger.LogInfo("✅ Windows video surface created for LibVLC");
            }
            
            return contentPanel;
        }

        protected override void ConnectHandler(ContentPanel platformView)
        {
            base.ConnectHandler(platformView);
            
            if (VirtualView is LibVLCVideoPlayer libVLCPlayer && platformView.Tag is LibVLCVideoPlayer)
            {
                Logger.LogInfo("🎬 Connected LibVLC handler to Windows surface");
                
                // Get the native window handle for video rendering
                try
                {
                    // Get main window handle - will be used by LibVLC for embedded rendering
                    Logger.LogInfo($"📺 Setting up LibVLC video rendering surface");
                    
                    // This will be used by LibVLC for embedded video rendering
                    // The actual video rendering setup happens when a video is loaded
                }
                catch (Exception ex)
                {
                    Logger.LogError($"❌ Failed to setup video surface: {ex.Message}");
                }
            }
        }
    }
}
