using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using TtsHub.App.ViewModels;
using System;
using System.Threading.Tasks;

namespace TtsHub.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is MainViewModel vm)
        {
            vm.OpenSettingsRequested += OnOpenSettingsRequested;
        }
    }

    private async void OnOpenSettingsRequested(object? sender, EventArgs e)
    {
        var settingsVm = App.Services!.GetRequiredService<SettingsViewModel>();
        var settingsWindow = new SettingsWindow
        {
            DataContext = settingsVm
        };

        // Wire up file pickers
        settingsVm.RequestSupertonicModelPath = async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = "Select Supertonic ONNX Model",
                AllowMultiple = false
            });
            return files.Count > 0 ? files[0].Path.LocalPath : null;
        };

        settingsVm.RequestPiperBinaryPath = async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = "Select Piper Executable",
                AllowMultiple = false
            });
            return files.Count > 0 ? files[0].Path.LocalPath : null;
        };

        settingsVm.RequestPiperVoicesFolderPath = async () =>
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new Avalonia.Platform.Storage.FolderPickerOpenOptions
            {
                Title = "Select Piper Voices Folder",
                AllowMultiple = false
            });
            return folders.Count > 0 ? folders[0].Path.LocalPath : null;
        };

        settingsVm.RequestClose = () => settingsWindow.Close();

        await settingsWindow.ShowDialog(this);
        
        // Refresh when dialog closes
        if (DataContext is MainViewModel vm)
        {
            vm.RefreshEngineStatusCommand.Execute(null);
        }
    }
}
