using CommunityToolkit.Maui;
using VidLingo.Services;
using VidLingo.Classes;
using VidLingo.Controls;
using Microsoft.Extensions.Logging;
using LibVLCSharp.MAUI;

#if WINDOWS
using VidLingo.Platforms.Windows;
#endif

namespace VidLingo;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        try
        {
            Logger.LogInfo("MauiProgram.CreateMauiApp started");
            
            var builder = MauiApp.CreateBuilder();
            Logger.LogInfo("MauiApp.CreateBuilder completed");

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .UseMauiCommunityToolkitMediaElement()
                .UseLibVLCSharp()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                })
                .ConfigureMauiHandlers(handlers =>
                {
#if WINDOWS
                    // Register custom handler for LibVLCVideoPlayer on Windows
                    handlers.AddHandler<LibVLCVideoPlayer, LibVLCVideoPlayerHandler>();
                    Logger.LogInfo("✅ LibVLCVideoPlayerHandler registered for Windows");
#endif
                });
            Logger.LogInfo("Basic configuration completed");
            Logger.LogInfo("Handlers configuration completed");
      
            builder.Services.AddTransient<IFolderPicker, WindowsFolderPicker>();
            Logger.LogInfo("Services registration completed");
            
            var app = builder.Build();
            Logger.LogInfo("MauiApp built successfully");
            
            return app;
        }
        catch (Exception ex)
        {
            Logger.LogError("Error in MauiProgram.CreateMauiApp", ex);
            throw;
        }
    }
}
