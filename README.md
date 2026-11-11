# Лабораторная работа №5: Делегаты и события

C#, .NET 8, WPF. Откройте GamesLab5.sln в Visual Studio.

- TimedClicker.Wpf — кликер на время и журнал очков (задание 1).
- EnemyClicker.Wpf — бой с событиями урона, противника и бонусных сфер (задание 2).
- EnemyEditor.Wpf — редактор шаблонов из Лабы 4.
- GamesLab5.Core — игровая логика без ссылок на WPF.
- GamesLab5.Checks — консольные проверки.

    dotnet build GamesLab5.sln -c Release
    dotnet run --project tests/GamesLab5.Checks/GamesLab5.Checks.csproj -c Release

Пакет содержит общую основу и отдельные обновления двух участников. Оригинальные PNG можно перенести кнопкой «Импорт PNG».
