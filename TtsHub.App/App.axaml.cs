using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using TtsHub.App.ViewModels;
using TtsHub.App.Views;
using TtsHub.Core.Models;
using TtsHub.Core.Services;

namespace TtsHub.App;

public partial class App : Application
{
    public static ServiceProvider? Services { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Setup Dependency Injection
        var services = new ServiceCollection();
        
        var settings = AppSettings.Load();
        services.AddSingleton(settings);
        services.AddSingleton(sp => new TtsService(sp.GetRequiredService<AppSettings>()));
        services.AddSingleton<AudioPlayer>();
        
        services.AddTransient<MainViewModel>();
        services.AddTransient<SettingsViewModel>();

        Services = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainViewModel = Services.GetRequiredService<MainViewModel>();
            desktop.MainWindow = new MainWindow
            {
                DataContext = mainViewModel
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
