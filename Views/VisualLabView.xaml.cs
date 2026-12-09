using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using TDBCheat.Models;
using TDBCheat.Services;
using WpfPath = System.Windows.Shapes.Path;

namespace TDBCheat.Views;

/// <summary>
/// Arena própria com bots caminhando e um ESP desenhado por cima (caixa, nome, vida,
/// distância, linhas e esqueleto). Tudo é simulado dentro do próprio aplicativo.
/// </summary>
public partial class VisualLabView : UserControl, ILabView
{
    private sealed class Bot
    {
        public string Name = "";
        public double X, Z, VX, VZ, Hp = 100, Phase, Flash, DeadTimer, ChangeTimer;
        public bool Dead;
        public Rect Screen = Rect.Empty;
    }

    private sealed class DamagePop
    {
        public Point P;
        public double Life = 0.8;
        public string Text = "";
    }

    private const double Horizon = 0.38;
    private static readonly string[] Names =
        { "Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Golf", "Hotel", "India", "Juliet", "Kilo", "Lima" };

    private static readonly Color[] EspColors =
    {
        Color.FromRgb(0xFF, 0x30, 0x30),
        Color.FromRgb(0x35, 0xF2, 0x6B),
        Color.FromRgb(0x35, 0xD9, 0xFF),
        Color.FromRgb(0xF5, 0xF5, 0xF5),
    };

    private static readonly Brush BodyBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x46)));
    private static readonly Brush FlashBrush = Frozen(new SolidColorBrush(Color.FromRgb(0xA0, 0x4A, 0x4A)));
    private static readonly Brush ShadowBrush = Frozen(new SolidColorBrush(Color.FromArgb(0x66, 0, 0, 0)));
    private static readonly Brush BarBgBrush = Frozen(new SolidColorBrush(Color.FromArgb(0xB0, 0, 0, 0)));

    private readonly AppSettings S = SettingsService.Current;
    private readonly Random _rng = new();
    private readonly List<Bot> _bots = new();
    private readonly List<DamagePop> _pops = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private TimeSpan _last;
    private double _fpsAcc;
    private int _fpsFrames, _kills;
    private double W, H;
    private Brush _espBrush = Brushes.Red;
    private int _espBrushIndex = -1;

    public VisualLabView()
    {
        InitializeComponent();
        DataContext = S;

        Fg.SizeChanged += (_, _) => BuildBackground();
        S.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppSettings.AccentIndex)) BuildBackground();
        };
        Loaded += (_, _) =>
        {
            BuildBackground();
            _last = _clock.Elapsed;
            CompositionTarget.Rendering -= OnFrame;
            CompositionTarget.Rendering += OnFrame;
        };
        Unloaded += (_, _) => CompositionTarget.Rendering -= OnFrame;
    }

    private static Brush Frozen(SolidColorBrush b) { b.Freeze(); return b; }

    // ---------------- ILabView ----------------

    private void Restart_Click(object sender, RoutedEventArgs e) => StartOrRestart();

    public void StartOrRestart()
    {
        _kills = 0;
        KillsText.Text = "Abates: 0";
        _pops.Clear();
        foreach (var b in _bots) Respawn(b);
        MainWindow.Instance?.ShowToast("Bots reiniciados");
    }

    public void Stop() { /* a arena é contínua; nada a parar */ }

    // ---------------- Cenário ----------------

    private void BuildBackground()
    {
        W = Fg.ActualWidth;
        H = Fg.ActualHeight;
        if (W < 10 || H < 10) return;

        Bg.Children.Clear();
        double hz = H * Horizon;
        var accent = (Color)Application.Current.Resources["AccentColor"];

        var sky = new Rectangle
        {
            Width = W, Height = hz,
            Fill = new LinearGradientBrush(Color.FromRgb(0x0A, 0x0A, 0x0F), Color.FromRgb(0x24, 0x0B, 0x10), 90)
        };
        Bg.Children.Add(sky);

        var ground = new Rectangle
        {
            Width = W, Height = H - hz + 2,
            Fill = new LinearGradientBrush(Color.FromRgb(0x1A, 0x1A, 0x20), Color.FromRgb(0x09, 0x09, 0x0C), 90)
        };
        Canvas.SetTop(ground, hz);
        Bg.Children.Add(ground);

        var gridBrush = new SolidColorBrush(Color.FromArgb(0x1C, 0xFF, 0xFF, 0xFF));
        for (int i = -14; i <= 14; i++)
        {
            Bg.Children.Add(new Line
            {
                X1 = W / 2, Y1 = hz,
                X2 = W / 2 + i * (W / 6.0), Y2 = H + 4,
                Stroke = gridBrush, StrokeThickness = 1
            });
        }
        foreach (double z in new[] { 9, 11, 13, 16, 20, 26, 34, 46, 62 })
        {
            double y = hz + (H - hz) * (10.0 / z) * 0.9;
            if (y > H + 2) continue;
            Bg.Children.Add(new Line { X1 = 0, X2 = W, Y1 = y, Y2 = y, Stroke = gridBrush, StrokeThickness = 1 });
        }

        Bg.Children.Add(new Line
        {
            X1 = 0, X2 = W, Y1 = hz, Y2 = hz,
            Stroke = new SolidColorBrush(accent) { Opacity = 0.55 }, StrokeThickness = 1.5
        });
    }

    private Point Project(double xm, double zm, out double scale)
    {
        scale = 10.0 / zm;
        double hz = H * Horizon;
        return new Point(W / 2 + xm * scale * (W / 16.0), hz + (H - hz) * scale * 0.9);
    }

    // ---------------- Bots ----------------

    private void Respawn(Bot b)
    {
        b.Z = 12 + _rng.NextDouble() * 34;
        double lim = 7 * b.Z / 10;
        b.X = (_rng.NextDouble() * 2 - 1) * lim;
        b.VX = (0.4 + _rng.NextDouble() * 1.4) * (_rng.Next(2) == 0 ? -1 : 1);
        b.VZ = (_rng.NextDouble() - 0.5) * 1.2;
        b.Hp = 100;
        b.Dead = false;
        b.Flash = 0;
        b.Phase = _rng.NextDouble() * 6;
        b.ChangeTimer = 1 + _rng.NextDouble() * 3;
    }

    private void SyncBotCount()
    {
        int want = Math.Clamp(S.BotCount, 1, 12);
        while (_bots.Count < want)
        {
            var b = new Bot { Name = Names[_bots.Count % Names.Length] };
            Respawn(b);
            _bots.Add(b);
        }
        while (_bots.Count > want) _bots.RemoveAt(_bots.Count - 1);
    }

    private void UpdateBot(Bot b, double dt)
    {
        if (b.Dead)
        {
            b.DeadTimer -= dt;
            if (b.DeadTimer <= 0) Respawn(b);
            return;
        }

        b.Flash = Math.Max(0, b.Flash - dt);
        b.ChangeTimer -= dt;
        if (b.ChangeTimer <= 0)
        {
            b.VX = (0.2 + _rng.NextDouble() * 1.6) * (_rng.Next(2) == 0 ? -1 : 1);
            b.VZ = (_rng.NextDouble() - 0.5) * 1.4;
            b.ChangeTimer = 1.5 + _rng.NextDouble() * 3;
        }

        b.X += b.VX * dt;
        b.Z += b.VZ * dt;
        if (b.Z < 12) { b.Z = 12; b.VZ = Math.Abs(b.VZ); }
        if (b.Z > 48) { b.Z = 48; b.VZ = -Math.Abs(b.VZ); }
        double lim = 7 * b.Z / 10;
        if (b.X > lim) { b.X = lim; b.VX = -Math.Abs(b.VX); }
        if (b.X < -lim) { b.X = -lim; b.VX = Math.Abs(b.VX); }
        b.Phase += dt * (4 + Math.Abs(b.VX) * 3);
    }

    // ---------------- Loop de render ----------------

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        double dt = Math.Min(0.1, (now - _last).TotalSeconds);
        _last = now;

        if (W < 10 || H < 10)
        {
            BuildBackground();
            if (W < 10) return;
        }

        _fpsAcc += dt;
        _fpsFrames++;
        if (_fpsAcc >= 0.5)
        {
            FpsText.Text = $"{_fpsFrames / _fpsAcc:0} FPS";
            _fpsAcc = 0;
            _fpsFrames = 0;
        }

        SyncBotCount();
        foreach (var b in _bots) UpdateBot(b, dt);

        UpdateEspBrush();
        Fg.Children.Clear();

        foreach (var b in _bots.Where(x => !x.Dead).OrderByDescending(x => x.Z))
            DrawBot(b);

        DrawPops(dt);
    }

    private void UpdateEspBrush()
    {
        int idx = Math.Clamp(S.EspColorIndex, 0, EspColors.Length - 1);
        if (idx == _espBrushIndex) return;
        _espBrushIndex = idx;
        var br = new SolidColorBrush(EspColors[idx]);
        br.Freeze();
        _espBrush = br;
    }

    // ---------------- Desenho ----------------

    private Line L(Point a, Point b, Brush stroke, double thickness, double opacity = 1)
    {
        var l = new Line
        {
            X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
            Stroke = stroke, StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Opacity = opacity, IsHitTestVisible = false
        };
        Fg.Children.Add(l);
        return l;
    }

    private TextBlock T(string text, double size, Brush brush)
    {
        var t = new TextBlock
        {
            Text = text, FontSize = size, Foreground = brush,
            FontWeight = FontWeights.SemiBold, IsHitTestVisible = false
        };
        t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Fg.Children.Add(t);
        return t;
    }

    private void DrawBot(Bot b)
    {
        var f = Project(b.X, b.Z, out double sc);
        double u = sc * H * 0.46;               // altura do bot em pixels
        if (u < 14) { b.Screen = Rect.Empty; return; }

        double cx = f.X, fy = f.Y, top = fy - u;
        var body = b.Flash > 0 ? FlashBrush : BodyBrush;
        double sw = Math.Sin(b.Phase) * 0.07 * u;

        // articulações
        var head = new Point(cx, top + 0.075 * u);
        var neck = new Point(cx, top + 0.15 * u);
        var pelvis = new Point(cx, top + 0.52 * u);
        var shL = new Point(cx - 0.12 * u, top + 0.19 * u);
        var shR = new Point(cx + 0.12 * u, top + 0.19 * u);
        var haL = new Point(cx - 0.15 * u + sw, top + 0.46 * u);
        var haR = new Point(cx + 0.15 * u - sw, top + 0.46 * u);
        var hiL = new Point(cx - 0.06 * u, pelvis.Y);
        var hiR = new Point(cx + 0.06 * u, pelvis.Y);
        var knL = new Point(cx - 0.07 * u - sw * 0.5, top + 0.76 * u);
        var knR = new Point(cx + 0.07 * u + sw * 0.5, top + 0.76 * u);
        var ftL = new Point(cx - 0.08 * u - sw, fy);
        var ftR = new Point(cx + 0.08 * u + sw, fy);

        // sombra no chão
        var shadow = new Ellipse { Width = u * 0.42, Height = u * 0.07, Fill = ShadowBrush, IsHitTestVisible = false };
        Canvas.SetLeft(shadow, cx - u * 0.21);
        Canvas.SetTop(shadow, fy - u * 0.035);
        Fg.Children.Add(shadow);

        // corpo
        L(neck, pelvis, body, 0.16 * u);
        L(shL, haL, body, 0.05 * u);
        L(shR, haR, body, 0.05 * u);
        L(hiL, knL, body, 0.07 * u);
        L(knL, ftL, body, 0.06 * u);
        L(hiR, knR, body, 0.07 * u);
        L(knR, ftR, body, 0.06 * u);
        var headShape = new Ellipse { Width = 0.13 * u, Height = 0.15 * u, Fill = body, IsHitTestVisible = false };
        Canvas.SetLeft(headShape, head.X - 0.065 * u);
        Canvas.SetTop(headShape, head.Y - 0.075 * u);
        Fg.Children.Add(headShape);

        // retângulo usado para clique e para o ESP
        double bx = cx - 0.21 * u, by = top - 0.03 * u, bw = 0.42 * u, bh = fy - by;
        b.Screen = new Rect(bx, by, bw, bh);

        if (!S.EspEnabled) return;
        var br = _espBrush;
        double thick = Math.Clamp(u * 0.012, 1, 2);

        if (S.EspSnaplines)
            L(new Point(W / 2, H), new Point(cx, fy), br, 1, 0.55);

        if (S.EspSkeleton)
        {
            double st = Math.Clamp(u * 0.009, 1, 1.8);
            L(neck, pelvis, br, st);
            L(shL, shR, br, st);
            L(neck, shL, br, st); L(neck, shR, br, st);
            L(shL, haL, br, st); L(shR, haR, br, st);
            L(hiL, hiR, br, st);
            L(pelvis, hiL, br, st); L(pelvis, hiR, br, st);
            L(hiL, knL, br, st); L(knL, ftL, br, st);
            L(hiR, knR, br, st); L(knR, ftR, br, st);
            var ring = new Ellipse
            {
                Width = 0.13 * u, Height = 0.15 * u, Stroke = br, StrokeThickness = st, IsHitTestVisible = false
            };
            Canvas.SetLeft(ring, head.X - 0.065 * u);
            Canvas.SetTop(ring, head.Y - 0.075 * u);
            Fg.Children.Add(ring);
        }

        if (S.EspBox) DrawCornerBox(bx, by, bw, bh, br, thick);

        if (S.EspHealth)
        {
            double t = Math.Clamp(b.Hp / 100.0, 0, 1);
            var bg = new Rectangle { Width = 4, Height = bh, Fill = BarBgBrush, IsHitTestVisible = false };
            Canvas.SetLeft(bg, bx - 8);
            Canvas.SetTop(bg, by);
            Fg.Children.Add(bg);

            var col = Color.FromRgb((byte)(255 * (1 - t)), (byte)(60 + 170 * t), 40);
            var fill = new Rectangle
            {
                Width = 4, Height = Math.Max(1, bh * t), Fill = new SolidColorBrush(col), IsHitTestVisible = false
            };
            Canvas.SetLeft(fill, bx - 8);
            Canvas.SetTop(fill, by + bh - fill.Height);
            Fg.Children.Add(fill);
        }

        double fs = Math.Clamp(u * 0.055, 9, 14);
        if (S.EspName)
        {
            var tb = T(b.Name, fs, br);
            Canvas.SetLeft(tb, cx - tb.DesiredSize.Width / 2);
            Canvas.SetTop(tb, by - tb.DesiredSize.Height - 2);
        }
        if (S.EspDistance)
        {
            var tb = T($"{b.Z:0} m", fs, br);
            Canvas.SetLeft(tb, cx - tb.DesiredSize.Width / 2);
            Canvas.SetTop(tb, by + bh + 2);
        }
    }

    private void DrawCornerBox(double x, double y, double w, double h, Brush br, double thickness)
    {
        double c = Math.Min(w, h) * 0.28;
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(new Point(x, y + c), false, false);
            ctx.LineTo(new Point(x, y), true, false);
            ctx.LineTo(new Point(x + c, y), true, false);

            ctx.BeginFigure(new Point(x + w - c, y), false, false);
            ctx.LineTo(new Point(x + w, y), true, false);
            ctx.LineTo(new Point(x + w, y + c), true, false);

            ctx.BeginFigure(new Point(x + w, y + h - c), false, false);
            ctx.LineTo(new Point(x + w, y + h), true, false);
            ctx.LineTo(new Point(x + w - c, y + h), true, false);

            ctx.BeginFigure(new Point(x + c, y + h), false, false);
            ctx.LineTo(new Point(x, y + h), true, false);
            ctx.LineTo(new Point(x, y + h - c), true, false);
        }
        g.Freeze();
        Fg.Children.Add(new WpfPath
        {
            Data = g, Stroke = br, StrokeThickness = thickness + 0.4,
            StrokeLineJoin = PenLineJoin.Miter, IsHitTestVisible = false
        });
    }

    private void DrawPops(double dt)
    {
        for (int i = _pops.Count - 1; i >= 0; i--)
        {
            var p = _pops[i];
            p.Life -= dt;
            if (p.Life <= 0) { _pops.RemoveAt(i); continue; }

            var tb = T(p.Text, 15, Brushes.White);
            tb.Opacity = Math.Min(1, p.Life / 0.5);
            Canvas.SetLeft(tb, p.P.X - tb.DesiredSize.Width / 2);
            Canvas.SetTop(tb, p.P.Y - (0.8 - p.Life) * 50);
        }
    }

    // ---------------- Interação ----------------

    private void Fg_MouseDown(object sender, MouseButtonEventArgs e)
    {
        var p = e.GetPosition(Fg);
        Bot? hit = null;
        foreach (var b in _bots)
        {
            if (b.Dead || b.Screen.IsEmpty) continue;
            var r = b.Screen;
            r.Inflate(6, 6);
            if (r.Contains(p) && (hit == null || b.Z < hit.Z)) hit = b;
        }
        if (hit == null) return;

        hit.Hp -= 34;
        hit.Flash = 0.12;
        _pops.Add(new DamagePop { P = p, Text = "-34" });

        if (hit.Hp <= 0)
        {
            hit.Dead = true;
            hit.DeadTimer = 1.5;
            _kills++;
            KillsText.Text = $"Abates: {_kills}";
        }
    }
}
