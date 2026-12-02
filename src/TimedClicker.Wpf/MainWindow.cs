using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using GamesLab5.Core.Common;
using GamesLab5.Core.Timed;
using GamesLab5.WpfShared;

namespace TimedClicker.Wpf;

public sealed class MainWindow : Window
{
    private readonly TimedController controller = new();
    private readonly Canvas scene = new() { Background = Brushes.White, ClipToBounds = true, MinHeight = 250 };
    private readonly SphereLayer layer;
    private readonly ListBox scoreLog = new() { BorderThickness = new Thickness(0), MinHeight = 100, MaxHeight = 225 };
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Stopwatch watch = Stopwatch.StartNew();
    private TimeSpan previous;
    private readonly TextBlock remaining, points, cooldown, effects;
    private readonly TextBlock status = Ui.Text("");
    private readonly TextBlock overlay = Ui.Text("Нажмите «Начать раунд».", 21, "#64748B");
    private readonly ComboBox duration = new() { Width = 110, Margin = new Thickness(0, 0, 10, 8), SelectedIndex = 0 };
    private readonly CheckBox bonuses = new() { Content = "Бонусы Лабы 3", Margin = new Thickness(6, 7, 0, 0) };

    public MainWindow()
    {
        layer = new SphereLayer(scene);
        var root = Ui.Shell(this, "Поймай сферу", "Лабораторная №5 · кликер на время и журнал очков");
        foreach (int seconds in new[] { 30, 60, 90 }) duration.Items.Add(new ComboBoxItem { Content = $"{seconds} секунд", Tag = seconds });
        duration.SelectedIndex = 0;
        var buttons = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        buttons.Children.Add(duration); buttons.Children.Add(Ui.Button("Начать раунд", Start)); buttons.Children.Add(bonuses);
        DockPanel.SetDock(buttons, Dock.Top); root.Children.Add(buttons);
        status.Margin = new Thickness(0, 12, 0, 0); DockPanel.SetDock(status, Dock.Bottom); root.Children.Add(status);
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(292) });
        root.Children.Add(grid);
        Canvas.SetLeft(overlay, 16); Canvas.SetTop(overlay, 16);
        overlay.IsHitTestVisible = false; scene.Children.Add(overlay);
        grid.Children.Add(Ui.Card(scene));
        var stats = new StackPanel();
        remaining = Ui.Stat(stats, "Осталось времени");
        points = Ui.Stat(stats, "Очки");
        cooldown = Ui.Stat(stats, "Перезарядка");
        effects = Ui.Text("", 13, "#475569"); stats.Children.Add(effects);
        var logTitle = Ui.Text("Журнал очков", 18); logTitle.Margin = new Thickness(0, 15, 0, 8);
        stats.Children.Add(logTitle); stats.Children.Add(scoreLog);
        var sidebar = Ui.Card(new ScrollViewer { Content = stats, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Grid.SetColumn(sidebar, 2); grid.Children.Add(sidebar);

        // Одно событие — два независимых обработчика: сцена и журнал.
        controller.ObjectAdded += OnObjectAdded;
        controller.ObjectRemoved += OnObjectRemoved;
        controller.ObjectRemoved += OnPointsLogged;
        controller.RoundStarted += OnRoundStarted;
        controller.StateChanged += OnStateChanged;
        scene.SizeChanged += OnSceneSizeChanged;
        scene.MouseLeftButtonDown += OnSceneClick;
        timer.Tick += Tick;
        Closed += OnClosed;
        Loaded += (_, _) => { ResizeScene(); previous = watch.Elapsed; timer.Start(); };
        OnStateChanged(controller, EventArgs.Empty);
    }

    private void OnObjectAdded(object sender, CControllerEventArgs e) => layer.Add(e.Sphere);
    private void OnObjectRemoved(object sender, CControllerEventArgs e) => layer.Remove(e.Sphere);
    private void OnPointsLogged(object sender, CControllerEventArgs e)
    {
        if (e.Reason != SceneRemovalReason.Collected || e.PointsAwarded <= 0) return;
        scoreLog.Items.Insert(0, e.Message);
        if (scoreLog.Items.Count > 100) scoreLog.Items.RemoveAt(100);
    }
    private void OnRoundStarted(object? sender, EventArgs e) => scoreLog.Items.Clear();
    private void OnStateChanged(object? sender, EventArgs e)
    {
        remaining.Text = $"{controller.RemainingTime:0.0} с";
        points.Text = $"{controller.Player.Points:0.0}";
        cooldown.Text = controller.BonusesEnabled ? $"{controller.Player.ClickTimer.Remaining:0.00} с" : "Без перезарядки";
        var active = controller.Player.Effects.Active.Concat(controller.Effects.Active).ToArray();
        effects.Text = active.Length == 0 ? "" : string.Join("\n", active.Select(x => $"{x.Name}: {x.Remaining:0.0} с"));
        status.Text = controller.LastAction;
        overlay.Visibility = controller.IsRunning ? Visibility.Collapsed : Visibility.Visible;
        overlay.Text = controller.Duration == 0 ? "Нажмите «Начать раунд»." : "Раунд завершён. Начните новый.";
    }

    private void Start(object sender, RoutedEventArgs e)
    {
        previous = watch.Elapsed;
        controller.Start((int)((ComboBoxItem)duration.SelectedItem).Tag, bonuses.IsChecked == true);
    }
    private void OnSceneSizeChanged(object sender, SizeChangedEventArgs e) => ResizeScene();
    private void ResizeScene()
    {
        if (scene.ActualWidth > 0 && scene.ActualHeight > 0)
            controller.ResizeScene(scene.ActualWidth, scene.ActualHeight);
    }
    private void OnSceneClick(object sender, MouseButtonEventArgs e)
    {
        AdvanceClock();
        Point point = e.GetPosition(scene);
        controller.TryClick(new ScenePoint(point.X, point.Y));
        e.Handled = true;
    }
    private void Tick(object? sender, EventArgs e) => AdvanceClock();
    private void AdvanceClock()
    {
        TimeSpan now = watch.Elapsed;
        double delta = (now - previous).TotalSeconds; previous = now;
        controller.Update(delta);
    }
    private void OnClosed(object? sender, EventArgs e)
    {
        timer.Stop(); timer.Tick -= Tick; watch.Stop();
        controller.ObjectAdded -= OnObjectAdded;
        controller.ObjectRemoved -= OnObjectRemoved;
        controller.ObjectRemoved -= OnPointsLogged;
        controller.RoundStarted -= OnRoundStarted;
        controller.StateChanged -= OnStateChanged;
    }
}
