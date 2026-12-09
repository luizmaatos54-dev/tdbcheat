using System.Windows;
using System.Windows.Media;
using TDBCheat.Models;
using TDBCheat.Services;

namespace TDBCheat;

public partial class App : Application
{
    /// <summary>Variações de vermelho disponíveis em Configurações.</summary>
    public static readonly (string Name, string Hex)[] Accents =
    {
        ("Vermelho", "#E5171F"),
        ("Carmesim", "#DC143C"),
        ("Sangue",   "#B3001B"),
        ("Neon",     "#FF3B30"),
    };

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            SettingsService.LogCrash(args.Exception);
            SettingsService.SaveNow();
            MessageBox.Show(
                "Ocorreu um erro inesperado, mas suas configurações foram salvas.\n\n" +
                args.Exception.Message + "\n\nDetalhes em: " + SettingsService.Dir,
                "TDB CHEAT", MessageBoxButton.OK, MessageBoxImage.Warning);
            args.Handled = true;
        };

        SettingsService.Load();
        ApplyAccent(SettingsService.Current.AccentIndex);
        SettingsService.Current.PropertyChanged += (_, a) =>
        {
            if (a.PropertyName == nameof(AppSettings.AccentIndex))
                ApplyAccent(SettingsService.Current.AccentIndex);
        };

        new MainWindow().Show();
    }

    public static void ApplyAccent(int index)
    {
        index = Math.Clamp(index, 0, Accents.Length - 1);
        var c = (Color)ColorConverter.ConvertFromString(Accents[index].Hex);
        var dark = Color.FromRgb((byte)(c.R * 0.45), (byte)(c.G * 0.45), (byte)(c.B * 0.45));

        Current.Resources["AccentColor"] = c;
        Current.Resources["AccentBrush"] = new SolidColorBrush(c);
        Current.Resources["AccentDarkBrush"] = new SolidColorBrush(dark);
    }
}
