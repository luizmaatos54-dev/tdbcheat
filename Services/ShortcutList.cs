using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace TDBCheat.Services;

/// <summary>Lista única de atalhos, usada na tela Início e em Configurações.</summary>
public static class ShortcutList
{
    public static readonly (string Key, string Desc)[] All =
    {
        ("F1", "Início"),
        ("F2", "Aim Lab"),
        ("F3", "Visual Lab"),
        ("F4", "Configurações"),
        ("F5", "Iniciar / reiniciar treino"),
        ("Esc", "Parar a sessão atual"),
        ("Ctrl + B", "Recolher / expandir menu"),
        ("Ctrl + S", "Salvar agora"),
    };

    public static UIElement Build()
    {
        var grid = new UniformGrid { Columns = 2 };
        var chipBg = (Brush)System.Windows.Application.Current.FindResource("Panel2Brush");
        var line = (Brush)System.Windows.Application.Current.FindResource("LineBrush");
        var text = (Brush)System.Windows.Application.Current.FindResource("TextBrush");
        var dim = (Brush)System.Windows.Application.Current.FindResource("DimBrush");

        foreach (var (key, desc) in All)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 16, 4), LastChildFill = true };
            var chip = new Border
            {
                Background = chipBg,
                BorderBrush = line,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 2, 8, 2),
                MinWidth = 70,
                Child = new TextBlock
                {
                    Text = key,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = text,
                    HorizontalAlignment = HorizontalAlignment.Center
                }
            };
            DockPanel.SetDock(chip, Dock.Left);
            var label = new TextBlock
            {
                Text = desc,
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = dim
            };
            row.Children.Add(chip);
            row.Children.Add(label);
            grid.Children.Add(row);
        }
        return grid;
    }
}
