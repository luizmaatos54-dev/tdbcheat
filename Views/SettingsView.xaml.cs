using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using TDBCheat.Services;

namespace TDBCheat.Views;

public partial class SettingsView : UserControl
{
    private readonly DispatcherTimer _confirmTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private bool _confirming;

    public SettingsView()
    {
        InitializeComponent();
        DataContext = SettingsService.Current;
        ShortcutsHost.Child = ShortcutList.Build();
        PathText.Text = SettingsService.FilePath;

        _confirmTimer.Tick += (_, _) => CancelConfirm();
        Unloaded += (_, _) => CancelConfirm();
    }

    private void SaveNow_Click(object sender, RoutedEventArgs e)
    {
        SettingsService.SaveNow();
        MainWindow.Instance?.ShowToast("Configurações salvas");
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.IO.Directory.CreateDirectory(SettingsService.Dir);
            SettingsService.SaveNow();
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{SettingsService.Dir}\"") { UseShellExecute = true });
        }
        catch
        {
            MainWindow.Instance?.ShowToast("Não foi possível abrir a pasta");
        }
    }

    // clique duplo de confirmação (evita restaurar por acidente)
    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (!_confirming)
        {
            _confirming = true;
            ResetBtn.Content = "CLIQUE DE NOVO PARA CONFIRMAR";
            _confirmTimer.Start();
            return;
        }

        CancelConfirm();
        SettingsService.ResetDefaults();
        MainWindow.Instance?.ShowToast("Padrões restaurados (recordes mantidos)");
    }

    private void CancelConfirm()
    {
        _confirmTimer.Stop();
        _confirming = false;
        ResetBtn.Content = "RESTAURAR PADRÕES";
    }
}
