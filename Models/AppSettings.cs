using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TDBCheat.Models;

/// <summary>Todas as configurações e estatísticas persistidas automaticamente.</summary>
public class AppSettings : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }

    // ---------- Aparência ----------
    private int _accentIndex;
    public int AccentIndex { get => _accentIndex; set => Set(ref _accentIndex, value); }

    private bool _animationsEnabled = true;
    public bool AnimationsEnabled { get => _animationsEnabled; set => Set(ref _animationsEnabled, value); }

    private bool _sidebarCollapsed;
    public bool SidebarCollapsed { get => _sidebarCollapsed; set => Set(ref _sidebarCollapsed, value); }

    private bool _hotkeysEnabled = true;
    public bool HotkeysEnabled { get => _hotkeysEnabled; set => Set(ref _hotkeysEnabled, value); }

    // ---------- Aim Lab ----------
    private int _aimMode;
    public int AimMode { get => _aimMode; set => Set(ref _aimMode, value); }

    private double _targetSize = 46;
    public double TargetSize { get => _targetSize; set => Set(ref _targetSize, value); }

    private double _targetSpeed = 220;
    public double TargetSpeed { get => _targetSpeed; set => Set(ref _targetSpeed, value); }

    private int _sessionSeconds = 30;
    public int SessionSeconds { get => _sessionSeconds; set => Set(ref _sessionSeconds, value); }

    private bool _showCrosshair = true;
    public bool ShowCrosshair { get => _showCrosshair; set => Set(ref _showCrosshair, value); }

    private int _crosshairStyle;
    public int CrosshairStyle { get => _crosshairStyle; set => Set(ref _crosshairStyle, value); }

    // ---------- Visual Lab ----------
    private bool _espEnabled = true;
    public bool EspEnabled { get => _espEnabled; set => Set(ref _espEnabled, value); }

    private bool _espBox = true;
    public bool EspBox { get => _espBox; set => Set(ref _espBox, value); }

    private bool _espName = true;
    public bool EspName { get => _espName; set => Set(ref _espName, value); }

    private bool _espHealth = true;
    public bool EspHealth { get => _espHealth; set => Set(ref _espHealth, value); }

    private bool _espDistance = true;
    public bool EspDistance { get => _espDistance; set => Set(ref _espDistance, value); }

    private bool _espSnaplines;
    public bool EspSnaplines { get => _espSnaplines; set => Set(ref _espSnaplines, value); }

    private bool _espSkeleton = true;
    public bool EspSkeleton { get => _espSkeleton; set => Set(ref _espSkeleton, value); }

    private int _espColorIndex;
    public int EspColorIndex { get => _espColorIndex; set => Set(ref _espColorIndex, value); }

    private int _botCount = 6;
    public int BotCount { get => _botCount; set => Set(ref _botCount, value); }

    // ---------- Estatísticas ----------
    private int _bestFlick;
    public int BestFlick { get => _bestFlick; set => Set(ref _bestFlick, value); }

    private int _bestTracking;
    public int BestTracking { get => _bestTracking; set => Set(ref _bestTracking, value); }

    private int _bestPrecision;
    public int BestPrecision { get => _bestPrecision; set => Set(ref _bestPrecision, value); }

    private int _totalSessions;
    public int TotalSessions { get => _totalSessions; set => Set(ref _totalSessions, value); }

    private int _totalHits;
    public int TotalHits { get => _totalHits; set => Set(ref _totalHits, value); }

    // ---------- Janela (sem notificação) ----------
    public double WindowWidth { get; set; }
    public double WindowHeight { get; set; }
    public double WindowLeft { get; set; } = -99999;
    public double WindowTop { get; set; } = -99999;

    /// <summary>Garante valores válidos mesmo se o arquivo for editado à mão.</summary>
    public void Sanitize()
    {
        _accentIndex = Math.Clamp(_accentIndex, 0, 3);
        _aimMode = Math.Clamp(_aimMode, 0, 2);
        _targetSize = Math.Clamp(_targetSize, 20, 90);
        _targetSpeed = Math.Clamp(_targetSpeed, 60, 420);
        _sessionSeconds = Math.Clamp(_sessionSeconds, 10, 180);
        _crosshairStyle = Math.Clamp(_crosshairStyle, 0, 2);
        _espColorIndex = Math.Clamp(_espColorIndex, 0, 3);
        _botCount = Math.Clamp(_botCount, 1, 12);
    }
}
