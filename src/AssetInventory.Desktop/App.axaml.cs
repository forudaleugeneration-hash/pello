using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AssetInventory.Desktop.ViewModels;
using AssetInventory.Desktop.Views;
using AvaloniaApp = Avalonia.Application;

namespace AssetInventory.Desktop;

public partial class App : AvaloniaApp
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}