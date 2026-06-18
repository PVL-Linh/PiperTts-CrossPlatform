using CommunityToolkit.Maui;
using TtsHub.App.ViewModels;
using TtsHub.Core.Models;
using TtsHub.Core.Services;

namespace TtsHub.App;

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
                fonts.AddFont("Inter-Regular.ttf", "InterRegular");
                fonts.AddFont("Inter-Medium.ttf", "InterMedium");
                fonts.AddFont("Inter-SemiBold.ttf", "InterSemiBold");
                fonts.AddFont("Inter-Bold.ttf", "InterBold");
            });

        // Register services
        var settings = AppSettings.Load();
        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton<TtsService>(sp =>
            new TtsService(sp.GetRequiredService<AppSettings>()));
        builder.Services.AddSingleton<AudioPlayer>();

        // ViewModels
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();

        // Pages
        builder.Services.AddTransient<Views.MainPage>();
        builder.Services.AddTransient<Views.SettingsPage>();

        return builder.Build();
    }
}
