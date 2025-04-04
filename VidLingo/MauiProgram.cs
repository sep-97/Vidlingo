using CommunityToolkit.Maui;
using LibVLCSharp.Shared;
using VidLingo.Services; 

namespace VidLingo
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .UseMauiCommunityToolkitMediaElement(); // Add this line to initialize MediaElement
            builder.Services.AddSingleton<IFolderPicker>(_ =>
            {
                #if ANDROID
                                                throw new PlatformNotSupportedException();
                #elif WINDOWS
                                                return new WindowsFolderPicker();
                #else
                                throw new PlatformNotSupportedException();
                #endif
            });
            builder.Services.AddSingleton<LibVLC>();
            builder.Services.AddSingleton<LibVLCSharp.Shared.MediaPlayer>(services =>
                new LibVLCSharp.Shared.MediaPlayer(services.GetRequiredService<LibVLC>()));
            return builder.Build();
        }
    }
}
