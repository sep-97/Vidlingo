using Microsoft.Extensions.Logging;
using VidLingo.Controls;
using VidLingo.Handlers;
using CommunityToolkit.Maui;

namespace VidLingo;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            })
            .ConfigureMauiHandlers(handlers =>
            {
#if WINDOWS
                // ثبت Handler سفارشی برای ویندوز
                handlers.AddHandler<FFmpegMediaView, FFmpegMediaViewHandler>();
#endif
            });

#if DEBUG
        // Debug logging فقط در صورت نیاز - می‌توانید این خط را کامنت کنید یا پکیج مورد نیاز را نصب کنید
        // builder.Logging.AddDebug();

        // یا از Console logging استفاده کنید:
        
#endif

        return builder.Build();
    }
}