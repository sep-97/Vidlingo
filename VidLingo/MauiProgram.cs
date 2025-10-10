using CommunityToolkit.Maui;
using VidLingo.Services;
using VidLingo.Classes;
using Microsoft.Extensions.Logging;
using LibVLCSharp.MAUI;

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
                .UseLibVLCSharp() // This registers VideoView handlers automatically
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });
            Logger.LogInfo("Basic configuration completed with LibVLCSharp native VideoView");
      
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
