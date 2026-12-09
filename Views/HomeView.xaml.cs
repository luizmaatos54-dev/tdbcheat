using System.Windows;
using System.Windows.Controls;
using TDBCheat.Services;

namespace TDBCheat.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
        DataContext = SettingsService.Current;
        ShortcutsHost.Child = ShortcutList.Build();
    }

    private void OpenAim_Click(object sender, RoutedEventArgs e) => MainWindow.Instance?.Navigate(1);
    private void OpenVisual_Click(object sender, RoutedEventArgs e) => MainWindow.Instance?.Navigate(2);
}
