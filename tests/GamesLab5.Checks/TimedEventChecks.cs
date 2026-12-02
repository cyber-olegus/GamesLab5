using GamesLab5.Core.Common;
using GamesLab5.Core.Collectables;
using GamesLab5.Core.Timed;

namespace GamesLab5.Checks;

internal static class TimedEventChecks
{
    private static TimedController Start()
    {
        var game = new TimedController(new Random(12));
        game.Start(30, false);
        return game;
    }
    private static ScenePoint Center(CCollectable s) => new(s.Position.X + s.Size / 2, s.Position.Y + s.Size / 2);

    [Check("События раунда: добавление приходит после изменения списка")]
    public static void SpawnAfterState()
    {
        var game = Start(); int notifications = 0;
        game.ObjectAdded += (sender, e) =>
        {
            Verify.True(ReferenceEquals(game, sender));
            Verify.True(game.Objects.Any(s => ReferenceEquals(s, e.Sphere)));
            Verify.True(e.Reason is null); notifications++;
        };
        game.Update(1.1);
        Verify.Equal(1, notifications);
    }

    [Check("Удаление сферы уведомляет отрисовку и отдельный журнал по очереди")]
    public static void TwoSubscribers()
    {
        var game = Start(); game.Update(1.1);
        var sphere = game.Objects.Single(); var calls = new List<string>();
        game.ObjectRemoved += (_, e) =>
        {
            Verify.True(!game.Objects.Any(s => ReferenceEquals(s, e.Sphere)));
            Verify.True(ReferenceEquals(sphere, e.Sphere));
            calls.Add("сцена");
        };
        game.ObjectRemoved += (_, e) =>
        {
            Verify.Equal(SceneRemovalReason.Collected, e.Reason);
            Verify.Near(game.Player.Points, e.PointsAwarded);
            Verify.True(e.PointsAwarded > 0 && e.Message.Contains("очков"));
            calls.Add("журнал");
        };
        Verify.True(game.TryClick(Center(sphere)));
        Verify.Equal("сцена,журнал", string.Join(",", calls));
        Verify.True(!game.TryClick(Center(sphere)));
        Verify.Equal(2, calls.Count);
    }

    [Check("Истечение жизни отправляет удаление без очков")]
    public static void Expired()
    {
        var game = Start(); game.Update(1.1);
        var sphere = game.Objects.Single();
        var removed = new List<CControllerEventArgs>();
        game.ObjectRemoved += (_, e) => removed.Add(e);
        game.Update(6.2);
        var hit = removed.Single(e => ReferenceEquals(e.Sphere, sphere));
        Verify.Equal(SceneRemovalReason.Expired, hit.Reason); Verify.Near(0, hit.PointsAwarded);
    }

    [Check("Размер сцены и новый раунд удаляют старые фигуры событиями")]
    public static void ResizeAndReset()
    {
        var game = Start(); var removed = new List<CControllerEventArgs>();
        game.ObjectRemoved += (_, e) => removed.Add(e);
        game.Update(1.1); var first = game.Objects.Single();
        game.ResizeScene(20, 20);
        game.ResizeScene(700, 400); game.Update(1.1); var second = game.Objects.Single();
        game.Start(30, false);
        Verify.Equal(2, removed.Count);
        Verify.True(ReferenceEquals(first, removed[0].Sphere) && ReferenceEquals(second, removed[1].Sphere));
        Verify.Equal(SceneRemovalReason.Resized, removed[0].Reason);
        Verify.Equal(SceneRemovalReason.Reset, removed[1].Reason);
        Verify.Equal(0, game.Objects.Count);
    }

    [Check("Конец раунда удаляет каждую видимую сферу и не добавляет новые")]
    public static void RoundEndNotifies()
    {
        var game = new TimedController(new Random(1)); game.Start(3, false); game.Update(1.2);
        int added = 0, removed = 0;
        game.ObjectAdded += (_, _) => added++;
        game.ObjectRemoved += (_, e) =>
        {
            Verify.Equal(SceneRemovalReason.RoundEnded, e.Reason); removed++;
        };
        game.Update(5); game.Update(5);
        Verify.Equal(0, added); Verify.Equal(1, removed);
    }

    [Check("Отписанный обработчик не получает следующие события")]
    public static void Unsubscribe()
    {
        var game = Start(); int calls = 0;
        SceneEvent listener = (_, _) => calls++;
        game.ObjectAdded += listener;
        game.Update(1.1);
        game.ObjectAdded -= listener;
        game.Update(1.1);
        Verify.Equal(1, calls);
        Verify.Equal(2, game.Objects.Count);
    }

    [Check("Промах не удаляет сферу и не добавляет сообщение в журнал")]
    public static void Miss()
    {
        var game = Start(); game.Update(1.1); int removed = 0;
        game.ObjectRemoved += (_, _) => removed++;
        Verify.True(!game.TryClick(new(-100, -100)));
        Verify.Equal(0, removed); Verify.Near(0, game.Player.Points);
    }

    [Check("Изменение состояния раунда приходит после запуска и начисления очков")]
    public static void StateNotifies()
    {
        var game = new TimedController(new Random(1));
        int started = 0; double seenPoints = -1;
        game.RoundStarted += (_, _) => { Verify.True(game.IsRunning); started++; };
        game.StateChanged += (_, _) => seenPoints = game.Player.Points;
        game.Start(30, false);
        Verify.Equal(1, started);
        game.Update(1.1); game.TryClick(Center(game.Objects.Single()));
        Verify.True(seenPoints > 0); Verify.Near(game.Player.Points, seenPoints);
    }
}
