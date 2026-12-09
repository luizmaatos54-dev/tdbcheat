using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using TDBCheat.Models;

namespace TDBCheat.Services;

/// <summary>Carrega e salva as configurações automaticamente (com debounce) em %AppData%\TDBCheat.</summary>
public static class SettingsService
{
    public static string Dir { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TDBCheat");

    public static string FilePath => System.IO.Path.Combine(Dir, "settings.json");

    public static AppSettings Current { get; private set; } = new();

    private static DispatcherTimer? _timer;

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                Current = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch
        {
            // arquivo corrompido: guarda cópia e começa do zero
            try { File.Move(FilePath, FilePath + ".bak", true); } catch { }
            Current = new AppSettings();
        }

        Current.Sanitize();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _timer.Tick += (_, _) => SaveNow();
        Current.PropertyChanged += (_, _) =>
        {
            _timer.Stop();
            _timer.Start();
        };
    }

    public static void SaveNow()
    {
        _timer?.Stop();
        try
        {
            Directory.CreateDirectory(Dir);
            var json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, FilePath, true);
        }
        catch
        {
            // falha de disco não deve derrubar o app
        }
    }

    /// <summary>Restaura as configurações (mantém recordes e estatísticas).</summary>
    public static void ResetDefaults()
    {
        var def = new AppSettings();
        foreach (var p in typeof(AppSettings).GetProperties())
        {
            if (!p.CanRead || !p.CanWrite) continue;
            if (p.Name.StartsWith("Best") || p.Name.StartsWith("Total") || p.Name.StartsWith("Window")) continue;
            p.SetValue(Current, p.GetValue(def));
        }
        SaveNow();
    }

    public static void LogCrash(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.AppendAllText(System.IO.Path.Combine(Dir, "crash.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\n\n");
        }
        catch { }
    }
}
