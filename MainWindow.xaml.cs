using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using TDBCheat.Models;
using TDBCheat.Services;
using TDBCheat.Views;

namespace TDBCheat;

public partial class MainWindow : Window
{
    public static MainWindow? Instance { get; private set; }

    private const double SidebarOpen = 210;
    private const double SidebarClosed = 64;

    private static readonly (string Title, string Sub)[] Pages =
    {
        ("Início", "Visão geral da sua evolução na Tropa."),
        ("Aim Lab", "Treino de mira em ambiente simulado — Flick, Tracking e Precisão."),
        ("Visual Lab", "ESP demonstrativo em arena própria, com bots de teste."),
        ("Configurações", "Tudo é salvo automaticamente a cada alteração."),
    };

    private readonly AppSettings S = SettingsService.Current;
    private readonly Dictionary<int, UserControl> _views = new();
    private int _current = -1;

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;

        // restaura tamanho/posição da última sessão
        if (S.WindowWidth >= MinWidth && S.WindowHeight >= MinHeight)
        {
            Width = S.WindowWidth;
            Height = S.WindowHeight;
        }
        if (S.WindowLeft > SystemParameters.VirtualScreenLeft - 50 &&
            S.WindowTop > SystemParameters.VirtualScreenTop - 10 &&
            S.WindowLeft < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100 &&
            S.WindowTop < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = S.WindowLeft;
            Top = S.WindowTop;
        }

        ApplySidebar(false);
        S.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppSettings.SidebarCollapsed)) ApplySidebar(true);
        };

        PreviewKeyDown += OnKey;
        StateChanged += (_, _) =>
        {
            RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            MaxBtn.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        };
        Closing += (_, _) =>
        {
            if (WindowState == WindowState.Normal)
            {
                S.WindowWidth = Width;
                S.WindowHeight = Height;
                S.WindowLeft = Left;
                S.WindowTop = Top;
            }
            (CurrentView as ILabView)?.Stop();
            SettingsService.SaveNow();
        };
        Loaded += (_, _) => Navigate(0);
    }

    private UserControl? CurrentView => _views.TryGetValue(_current, out var v) ? v : null;

    // ---------------- Navegação ----------------

    private UserControl GetView(int index)
    {
        if (_views.TryGetValue(index, out var v)) return v;
        v = index switch
        {
            0 => new HomeView(),
            1 => new AimLabView(),
            2 => new VisualLabView(),
            _ => new SettingsView(),
        };
        _views[index] = v;
        return v;
    }

    public void Navigate(int index)
    {
        index = Math.Clamp(index, 0, Pages.Length - 1);
        if (index == _current) return;

        (CurrentView as ILabView)?.Stop();
        _current = index;

        var view = GetView(index);
        Host.Content = view;
        PageTitle.Text = Pages[index].Title;
        PageSub.Text = Pages[index].Sub;

        switch (index)
        {
            case 0: NavHome.IsChecked = true; break;
            case 1: NavAim.IsChecked = true; break;
            case 2: NavVisual.IsChecked = true; break;
            default: NavSettings.IsChecked = true; break;
        }

        AnimateIn(view);
    }

    private void AnimateIn(UserControl view)
    {
        view.BeginAnimation(OpacityProperty, null);
        if (view.RenderTransform is TranslateTransform old) old.BeginAnimation(TranslateTransform.YProperty, null);

        if (!S.AnimationsEnabled)
        {
            view.Opacity = 1;
            view.RenderTransform = Transform.Identity;
            return;
        }

        var tt = new TranslateTransform(0, 14);
        view.RenderTransform = tt;
        view.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
        tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(260))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender == NavHome) Navigate(0);
        else if (sender == NavAim) Navigate(1);
        else if (sender == NavVisual) Navigate(2);
        else Navigate(3);
    }

    // ---------------- Menu lateral ----------------

    private void ApplySidebar(bool animate)
    {
        double to = S.SidebarCollapsed ? SidebarClosed : SidebarOpen;
        Sidebar.BeginAnimation(WidthProperty, null);

        if (animate && S.AnimationsEnabled)
        {
            var anim = new DoubleAnimation(Sidebar.Width, to, TimeSpan.FromMilliseconds(240))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            anim.Completed += (_, _) =>
            {
                Sidebar.BeginAnimation(WidthProperty, null);
                Sidebar.Width = to;
            };
            Sidebar.BeginAnimation(WidthProperty, anim);
        }
        else
        {
            Sidebar.Width = to;
        }
    }

    private void ToggleSidebar_Click(object sender, RoutedEventArgs e) => S.SidebarCollapsed = !S.SidebarCollapsed;

    // ---------------- Atalhos de teclado ----------------

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (!S.HotkeysEnabled) return;
        bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;

        switch (e.Key)
        {
            case Key.F1: Navigate(0); break;
            case Key.F2: Navigate(1); break;
            case Key.F3: Navigate(2); break;
            case Key.F4: Navigate(3); break;
            case Key.F5: (CurrentView as ILabView)?.StartOrRestart(); break;
            case Key.Escape: (CurrentView as ILabView)?.Stop(); break;
            case Key.B when ctrl: S.SidebarCollapsed = !S.SidebarCollapsed; break;
            case Key.S when ctrl:
                SettingsService.SaveNow();
                ShowToast("Configurações salvas");
                break;
            default: return;
        }
        e.Handled = true;
    }

    // ---------------- Notificação ----------------

    public void ShowToast(string text)
    {
        ToastText.Text = text;
        var a = new DoubleAnimationUsingKeyFrames();
        a.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180))));
        a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1900))));
        a.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2250))));
        Toast.BeginAnimation(OpacityProperty, a);
    }

    // ---------------- Barra de título ----------------

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
