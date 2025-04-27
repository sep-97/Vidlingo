using CommunityToolkit.Maui;
using LibVLCSharp.Shared;
using VidLingo.Controls;
using VidLingo.Handlers;
using VidLingo.Services; 

namespace VidLingo
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            // Initialize LibVLC first
            Core.Initialize();

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                 .ConfigureMauiHandlers(handlers =>
                 {
                     // Make sure you register it properly:
                     handlers.AddHandler<Controls.MediaViewer, Handlers.MediaViewerHandler>();
                 })
                .UseMauiCommunityToolkit()
                .UseMauiCommunityToolkitMediaElement(); // Add this line to initialize MediaElement

            // Register the MediaViewer handler
            builder.ConfigureMauiHandlers(handlers =>
            {
                handlers.AddHandler<MediaViewer, MediaViewerHandler>();
            });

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

            builder.Services.AddSingleton<LibVLC>(provider => new LibVLC());
            builder.Services.AddSingleton<LibVLCSharp.Shared.MediaPlayer>(services =>
                new LibVLCSharp.Shared.MediaPlayer(services.GetRequiredService<LibVLC>()));

            return builder.Build();
        }
    }
}
