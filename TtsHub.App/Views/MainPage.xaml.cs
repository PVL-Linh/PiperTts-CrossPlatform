using TtsHub.App.ViewModels;

namespace TtsHub.App.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _vm;

    public MainPage(MainViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Refresh engine status whenever user comes back from settings
        _vm.RefreshEngineStatusCommand.Execute(null);
    }
}
