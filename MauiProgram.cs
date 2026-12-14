using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Media;
using Microsoft.Extensions.Logging;
using VozNotas.Data;
using VozNotas.Services;
using VozNotas.ViewModels;

namespace VozNotas
{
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
            });

#if DEBUG
            builder.Logging.AddDebug();
#endif
            builder.Services.AddSingleton<NotaRepository>();

            // Motor en línea (respaldo)
            builder.Services.AddSingleton<ISpeechToText>(SpeechToText.Default);
            builder.Services.AddSingleton<VozService>();

            // Motor activo: Vosk (offline)
            builder.Services.AddSingleton<IVozService, VoskService>();

#if ANDROID
            builder.Services.AddSingleton<IEscuchaControl, EscuchaControl>();
#endif

            builder.Services.AddSingleton<MainViewModel>();
            builder.Services.AddSingleton<MainPage>();
            return builder.Build();
        }
    }
}