using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using TDBCheat.Models;
using TDBCheat.Services;

namespace TDBCheat.Views;

public partial class AimLabView : UserControl, ILabView
{
    private sealed class Target
    {
        public Ellipse Shape = new() { IsHitTestVisible = false };
        public double X, Y, R, CurR, VX, VY, Age, Life, DirTimer;
    }

    private readonly AppSettings S = SettingsService.Current;
    private readonly Random _rng = new();
    private readonly List<Target> _targets = new();
    private readonly Stopwatch _clock = new();
    private readonly Canvas _cross = new() { IsHitTestVisible = false };

    private bool _running;
    private int _mode;                 // modo travado durante a sessão
    private TimeSpan _last;
    private double _timeLeft, _totalTime, _onTarget, _reactionSum;
    private int _score, _hits, _misses, _reactionCount;
    private Brush _targetBrush = Brushes.Red;

    public AimLabView()
    {
        InitializeComponent();
        DataContext = S;

        Arena.Children.Add(_cross);
        Panel.SetZIndex(_cross, 1000);
        _cross.Visibility = Visibility.Collapsed;

        S.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppSettings.AimMode) && !_running) ShowIdle();
        };
        Unloaded += (_, _) => { if (_running) Stop(); };

        ShowIdle();
    }

    // ---------------- Controle de sessão ----------------

    private void Start_Click(object sender, RoutedEventArgs e) => StartOrRestart();

    public void StartOrRestart()
    {
        Stop();
        Begin();
    }

    public void Stop()
    {
        if (!_running) return;
        EndSession(finished: false);
    }

    private void Begin()
    {
        ClearTargets();
        _mode = S.AimMode;
        _score = _hits = _misses = _reactionCount = 0;
        _reactionSum = _onTarget = _totalTime = 0;
        _timeLeft = S.SessionSeconds;
        _running = true;

        var accent = (Color)Application.Current.Resources["AccentColor"];
        _targetBrush = MakeTargetBrush(accent);

        BuildCrosshair();
        _cross.Visibility = S.ShowCrosshair ? Visibility.Visible : Visibility.Collapsed;
        Arena.Cursor = S.ShowCrosshair ? Cursors.None : Cursors.Cross;
        Overlay.Visibility = Visibility.Collapsed;
        RecordText.Visibility = Visibility.Collapsed;
        StartBtn.Content = "REINICIAR  (F5)";
        HitsLabel.Text = _mode == 1 ? "NO ALVO" : "ACERTOS";

        int count = _mode == 0 ? 3 : _mode == 2 ? 2 : 1;
        for (int i = 0; i < count; i++) Spawn();

        UpdateHud();
        _clock.Restart();
        _last = _clock.Elapsed;
        CompositionTarget.Rendering -= OnFrame;
        CompositionTarget.Rendering += OnFrame;
    }

    private void EndSession(bool finished)
    {
        CompositionTarget.Rendering -= OnFrame;
        _running = false;
        _clock.Stop();
        ClearTargets();
        _cross.Visibility = Visibility.Collapsed;
        Arena.Cursor = Cursors.Arrow;
        StartBtn.Content = "INICIAR  (F5)";

        if (!finished)
        {
            ShowIdle();
            return;
        }

        // ---- resultado + recordes (salvos automaticamente) ----
        bool record = false;
        switch (_mode)
        {
            case 0: if (_score > S.BestFlick) { S.BestFlick = _score; record = true; } break;
            case 1: if (_score > S.BestTracking) { S.BestTracking = _score; record = true; } break;
            default: if (_score > S.BestPrecision) { S.BestPrecision = _score; record = true; } break;
        }
        S.TotalSessions++;
        S.TotalHits += _hits;

        string acc = AccuracyText();
        string react = _reactionCount > 0 ? $"{_reactionSum / _reactionCount:0} ms" : "—";
        OverlayTitle.Text = "SESSÃO FINALIZADA";
        OverlayBody.Text = _mode == 1
            ? $"Pontos: {_score}\nTempo no alvo: {_onTarget:0.0}s de {_totalTime:0.0}s  ({acc})"
            : $"Pontos: {_score}\nAcertos: {_hits}  •  Erros: {_misses}  •  Precisão: {acc}\nReação média: {react}";
        RecordText.Visibility = record ? Visibility.Visible : Visibility.Collapsed;
        Overlay.Visibility = Visibility.Visible;
        MainWindow.Instance?.ShowToast(record ? "Novo recorde salvo!" : "Sessão salva");
    }

    private void ShowIdle()
    {
        OverlayTitle.Text = "PRONTO PARA TREINAR";
        OverlayBody.Text = S.AimMode switch
        {
            0 => "FLICK — clique nos alvos o mais rápido que conseguir. Cliques errados custam pontos.",
            1 => "TRACKING — mantenha a mira em cima do alvo em movimento pelo maior tempo possível.",
            _ => "PRECISÃO — alvos pequenos e de vida curta. Foco total em cada clique.",
        } + $"\n\nDuração: {S.SessionSeconds}s  •  Ajustes em Configurações (F4)";
        RecordText.Visibility = Visibility.Collapsed;
        Overlay.Visibility = Visibility.Visible;
    }

    // ---------------- Loop do jogo ----------------

    private void OnFrame(object? sender, EventArgs e)
    {
        if (!_running) return;

        var now = _clock.Elapsed;
        double dt = Math.Min(0.1, (now - _last).TotalSeconds);
        _last = now;

        _timeLeft -= dt;
        if (_timeLeft <= 0)
        {
            _timeLeft = 0;
            UpdateHud();
            EndSession(finished: true);
            return;
        }
        _totalTime += dt;

        double w = Arena.ActualWidth, h = Arena.ActualHeight;

        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            var t = _targets[i];
            if (_mode == 1)
            {
                MoveTracking(t, dt, w, h);
                t.CurR = t.R;
            }
            else
            {
                t.Age += dt;
                if (t.Age >= t.Life)
                {
                    RemoveTarget(t);
                    Spawn();
                    continue;
                }
                double grow = Math.Min(1, 0.3 + t.Age / 0.12 * 0.7);
                double fadeStart = t.Life * 0.7;
                double fade = t.Age > fadeStart ? 1 - (t.Age - fadeStart) / (t.Life - fadeStart) * 0.45 : 1;
                t.CurR = t.R * grow * fade;
            }
            PlaceShape(t);
        }

        if (_mode == 1 && _targets.Count > 0)
        {
            var t = _targets[0];
            var mp = Mouse.GetPosition(Arena);
            bool on = Arena.IsMouseOver && Dist(mp.X, mp.Y, t.X, t.Y) <= t.R;
            if (on) _onTarget += dt;
            t.Shape.Stroke = on ? Brushes.White : Brushes.Transparent;
            t.Shape.StrokeThickness = 3;
            _score = (int)(_onTarget * 100);
        }

        UpdateHud();
    }

    private void MoveTracking(Target t, double dt, double w, double h)
    {
        t.DirTimer -= dt;
        if (t.DirTimer <= 0)
        {
            double ang = _rng.NextDouble() * Math.PI * 2;
            double speed = S.TargetSpeed * (0.6 + _rng.NextDouble() * 0.8);
            t.VX = Math.Cos(ang) * speed;
            t.VY = Math.Sin(ang) * speed;
            t.DirTimer = 0.5 + _rng.NextDouble() * 0.9;
        }
        t.X += t.VX * dt;
        t.Y += t.VY * dt;
        if (t.X < t.R) { t.X = t.R; t.VX = Math.Abs(t.VX); }
        if (t.X > w - t.R) { t.X = Math.Max(t.R, w - t.R); t.VX = -Math.Abs(t.VX); }
        if (t.Y < t.R) { t.Y = t.R; t.VY = Math.Abs(t.VY); }
        if (t.Y > h - t.R) { t.Y = Math.Max(t.R, h - t.R); t.VY = -Math.Abs(t.VY); }
    }

    // ---------------- Alvos ----------------

    private void Spawn()
    {
        double diameter = _mode switch
        {
            1 => S.TargetSize * 1.3,
            2 => Math.Max(14, S.TargetSize * 0.45),
            _ => S.TargetSize,
        };
        double r = diameter / 2;
        double w = Arena.ActualWidth > 80 ? Arena.ActualWidth : 640;
        double h = Arena.ActualHeight > 80 ? Arena.ActualHeight : 400;

        var t = new Target
        {
            R = r,
            CurR = r,
            Life = _mode == 2 ? 1.6 : 2.0,
            DirTimer = 0,
        };

        for (int attempt = 0; attempt < 12; attempt++)
        {
            t.X = r + 6 + _rng.NextDouble() * Math.Max(1, w - 2 * r - 12);
            t.Y = r + 6 + _rng.NextDouble() * Math.Max(1, h - 2 * r - 12);
            bool clear = true;
            foreach (var o in _targets)
                if (Dist(t.X, t.Y, o.X, o.Y) < r + o.R + 10) { clear = false; break; }
            if (clear) break;
        }

        t.Shape.Fill = _targetBrush;
        t.Shape.Stroke = Brushes.Transparent;
        _targets.Add(t);
        Arena.Children.Add(t.Shape);
        PlaceShape(t);
    }

    private void PlaceShape(Target t)
    {
        double d = Math.Max(2, t.CurR * 2);
        t.Shape.Width = d;
        t.Shape.Height = d;
        Canvas.SetLeft(t.Shape, t.X - t.CurR);
        Canvas.SetTop(t.Shape, t.Y - t.CurR);
    }

    private void RemoveTarget(Target t)
    {
        Arena.Children.Remove(t.Shape);
        _targets.Remove(t);
    }

    private void ClearTargets()
    {
        foreach (var t in _targets) Arena.Children.Remove(t.Shape);
        _targets.Clear();
        // remove anéis de acerto remanescentes
        for (int i = Arena.Children.Count - 1; i >= 0; i--)
            if (Arena.Children[i] != _cross) Arena.Children.RemoveAt(i);
    }

    private static Brush MakeTargetBrush(Color accent)
    {
        var dark = Color.FromRgb(20, 6, 8);
        var b = new RadialGradientBrush();
        b.GradientStops.Add(new GradientStop(Colors.White, 0.0));
        b.GradientStops.Add(new GradientStop(Colors.White, 0.18));
        b.GradientStops.Add(new GradientStop(accent, 0.18));
        b.GradientStops.Add(new GradientStop(accent, 0.46));
        b.GradientStops.Add(new GradientStop(dark, 0.46));
        b.GradientStops.Add(new GradientStop(dark, 0.64));
        b.GradientStops.Add(new GradientStop(accent, 0.64));
        b.GradientStops.Add(new GradientStop(accent, 1.0));
        b.Freeze();
        return b;
    }

    // ---------------- Mouse ----------------

    private void Arena_MouseMove(object sender, MouseEventArgs e)
    {
        var p = e.GetPosition(Arena);
        Canvas.SetLeft(_cross, p.X);
        Canvas.SetTop(_cross, p.Y);
    }

    private void Arena_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!_running || _mode == 1) return;

        var p = e.GetPosition(Arena);
        Target? best = null;
        double bestD = double.MaxValue;
        foreach (var t in _targets)
        {
            double d = Dist(p.X, p.Y, t.X, t.Y);
            if (d <= t.CurR && d < bestD) { best = t; bestD = d; }
        }

        if (best != null)
        {
            _hits++;
            _reactionSum += best.Age * 1000;
            _reactionCount++;
            int basePts = _mode == 2 ? 150 : 100;
            int bonus = (int)Math.Max(0, (best.Life - best.Age) / best.Life * 100);
            _score += basePts + bonus;
            Pop(best.X, best.Y, best.R);
            RemoveTarget(best);
            Spawn();
        }
        else
        {
            _misses++;
            _score = Math.Max(0, _score - 25);
        }
        UpdateHud();
    }

    private void Pop(double x, double y, double r)
    {
        if (!S.AnimationsEnabled) return;
        var ring = new Ellipse
        {
            Width = r * 2,
            Height = r * 2,
            Stroke = Brushes.White,
            StrokeThickness = 2.5,
            IsHitTestVisible = false,
            RenderTransformOrigin = new Point(0.5, 0.5),
        };
        var sc = new ScaleTransform(1, 1);
        ring.RenderTransform = sc;
        Canvas.SetLeft(ring, x - r);
        Canvas.SetTop(ring, y - r);
        Arena.Children.Add(ring);

        var dur = TimeSpan.FromMilliseconds(280);
        var fade = new DoubleAnimation(1, 0, dur);
        fade.Completed += (_, _) => Arena.Children.Remove(ring);
        ring.BeginAnimation(OpacityProperty, fade);
        sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 1.9, dur));
        sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 1.9, dur));
    }

    // ---------------- Crosshair & HUD ----------------

    private void BuildCrosshair()
    {
        _cross.Children.Clear();

        void AddLine(double x1, double y1, double x2, double y2) =>
            _cross.Children.Add(new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = Brushes.White, StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            });

        void Dot(double size, bool fill)
        {
            var e = new Ellipse { Width = size, Height = size };
            if (fill) e.Fill = Brushes.White; else { e.Stroke = Brushes.White; e.StrokeThickness = 2; }
            Canvas.SetLeft(e, -size / 2);
            Canvas.SetTop(e, -size / 2);
            _cross.Children.Add(e);
        }

        switch (S.CrosshairStyle)
        {
            case 0:
                AddLine(-13, 0, -4, 0); AddLine(4, 0, 13, 0);
                AddLine(0, -13, 0, -4); AddLine(0, 4, 0, 13);
                break;
            case 1:
                Dot(6, true);
                break;
            default:
                Dot(20, false);
                Dot(4, true);
                break;
        }
    }

    private string AccuracyText()
    {
        if (_mode == 1)
            return _totalTime > 0 ? $"{_onTarget / _totalTime * 100:0}%" : "—";
        int shots = _hits + _misses;
        return shots > 0 ? $"{_hits * 100.0 / shots:0}%" : "—";
    }

    private void UpdateHud()
    {
        TimeText.Text = $"{_timeLeft:0.0}s";
        ScoreText.Text = _score.ToString();
        AccText.Text = AccuracyText();
        HitsText.Text = _mode == 1 ? $"{_onTarget:0.0}s" : _hits.ToString();
        ReactText.Text = _reactionCount > 0 ? $"{_reactionSum / _reactionCount:0} ms" : "—";
    }

    private static double Dist(double x1, double y1, double x2, double y2)
    {
        double dx = x1 - x2, dy = y1 - y2;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
