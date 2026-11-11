using System.Windows;
using GamesLab5.WpfShared;

namespace TimedClicker.Wpf;

public sealed class MainWindow : Window
{
    public MainWindow()
    {
        var root = Ui.Shell(this, "Лабораторная работа №5", "Общая основа готова");
        root.Children.Add(Ui.Card(Ui.Text("Добавьте часть 02-your-part, чтобы запустить кликер на время с событиями.")));
    }
}
