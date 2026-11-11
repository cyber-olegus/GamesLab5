using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GamesLab5.Core.Collectables;

namespace GamesLab5.WpfShared;

/// <summary>Только представление: одна фигура создаётся на одну появившуюся сферу.</summary>
internal sealed class SphereLayer(Canvas canvas)
{
    private readonly Dictionary<CCollectable, FrameworkElement> visuals = new();

    public void Add(CCollectable sphere)
    {
        if (visuals.ContainsKey(sphere)) return;
        var view = new Grid { Width = sphere.Size, Height = sphere.Size, ToolTip = sphere.Description };
        view.Children.Add(new Ellipse { Fill = Ui.Brush(sphere.Color), Stroke = Brushes.White, StrokeThickness = 2 });
        view.Children.Add(new TextBlock
        {
            Text = sphere.Label, Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false
        });
        Canvas.SetLeft(view, sphere.Position.X);
        Canvas.SetTop(view, sphere.Position.Y);
        visuals.Add(sphere, view);
        canvas.Children.Add(view);
    }

    public void Remove(CCollectable sphere)
    {
        if (visuals.Remove(sphere, out var view)) canvas.Children.Remove(view);
    }
}
