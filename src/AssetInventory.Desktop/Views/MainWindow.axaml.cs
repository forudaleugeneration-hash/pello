using Avalonia.Controls;
using AssetInventory.Desktop.ViewModels;

namespace AssetInventory.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext ??= new MainWindowViewModel();
    }
}