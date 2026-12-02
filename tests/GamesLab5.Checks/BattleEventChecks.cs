using GamesLab5.Core.Collectables;
using GamesLab5.Core.Combat;
using GamesLab5.Core.Common;
using GamesLab5.Core.Numbers;
using GamesLab5.Core.Persistence;
using GamesLab5.Core.Templates;

namespace GamesLab5.Checks;

internal static class BattleEventChecks
{
    private static BigNumber N(int n) => new(n);
    private static ScenePoint Center(CCollectable s) => new(s.Position.X + s.Size / 2, s.Position.Y + s.Size / 2);
    private sealed class FixedRandom(double roll) : Random { public override double NextDouble() => roll; }
    private sealed class Temp : IDisposable
    {
        private readonly string root = Path.Combine(Path.GetTempPath(), "lab5-events-" + Guid.NewGuid().ToString("N"));
        public Temp() => Directory.CreateDirectory(root);
        public string FileAt(string name) => Path.Combine(root, name);
        public void Dispose() => Directory.Delete(root, true);
    }
    private static GameSession Start(Temp temp, double roll = .2, int life = 100, Random? random = null)
    {
        string path = temp.FileAt("enemies.json");
        var saver = new JsonEnemySaver();
        saver.Save([new CNormalEnemyTemplate("Цель", "goblin_1.png", life, 1, 30, 1, 1)], path);
        var game = new GameSession(saver, new PlayerSaver(), random ?? new FixedRandom(roll));
        game.LoadTemplates(path);
        return game;
    }

    [Check("Событие удара содержит снимок здоровья после изменения")]
    public static void DamageSnapshot()
    {
        IEnemy enemy = new CNormalEnemy("Цель", N(30), N(7), "a.png");
        var hits = new List<EnemyDamagedEventArgs>();
        enemy.Damaged += (sender, e) => { Verify.True(ReferenceEquals(enemy, sender)); hits.Add(e); };
        enemy.TakeDamage(N(10)); enemy.TakeDamage(N(5)); enemy.TakeDamage(BigNumber.Zero);
        Verify.Equal(2, hits.Count); Verify.Equal(N(20), hits[0].CurrentLife);
        Verify.Equal(N(15), hits[1].CurrentLife); Verify.Equal(N(10), hits[0].Hit.Damage);
    }

    [Check("Заблокированный удар и лечение сообщают об исходе один раз")]
    public static void SpecialHits()
    {
        IEnemy shield = new CShieldedEnemy("Щит", N(30), N(7), "a.png", 1);
        IEnemy healer = new CHealingEnemy("Лечение", N(30), N(7), "a.png", 1, 5, new FixedRandom(0));
        int blocked = 0, healed = 0;
        shield.Damaged += (_, e) => { Verify.Equal(BigNumber.Zero, e.Hit.Damage); blocked++; };
        healer.Damaged += (_, e) => { Verify.Equal(N(30), e.CurrentLife); healed++; };
        shield.TakeDamage(N(10)); healer.TakeDamage(N(10));
        Verify.Equal(1, blocked); Verify.Equal(1, healed);
    }

    [Check("Смертельный удар приходит раньше замены противника и счётчиков")]
    public static void LethalOrder()
    {
        using var temp = new Temp(); var game = Start(temp, life: 10);
        var old = game.CurrentEnemy; var calls = new List<string>();
        game.EnemyDamaged += (_, e) =>
        {
            Verify.True(ReferenceEquals(old, e.Enemy) && e.Hit.DefeatedNow);
            Verify.Equal(BigNumber.Zero, e.CurrentLife); calls.Add("урон");
        };
        game.EnemyChanged += (_, e) =>
        {
            Verify.True(ReferenceEquals(old, e.Previous) && ReferenceEquals(game.CurrentEnemy, e.Current));
            Verify.Equal(N(30), game.Player.Gold); calls.Add("замена");
        };
        game.StateChanged += (_, _) => calls.Add("счётчики");
        game.Attack();
        Verify.Equal("урон,замена,счётчики", string.Join(",", calls)); Verify.Equal(1, game.Victories);
    }

    [Check("После перезапуска старый противник отписан")]
    public static void OldEnemyDetached()
    {
        using var temp = new Temp(); var game = Start(temp);
        IEnemy old = game.CurrentEnemy!;
        int changes = 0, hits = 0;
        game.EnemyChanged += (_, _) => changes++;
        game.EnemyDamaged += (_, _) => hits++;
        game.Restart(); old.TakeDamage(N(1)); game.Attack();
        game.Restart(); game.Attack();
        Verify.Equal(2, changes); Verify.Equal(2, hits);
    }

    [Check("Загрузка прогресса уведомляет о новом противнике")]
    public static void LoadNotifies()
    {
        using var temp = new Temp(); var game = Start(temp, life: 10); game.Attack();
        string path = temp.FileAt("progress.json"); game.SaveProgress(path); game.Restart();
        IEnemy old = game.CurrentEnemy!; int changes = 0;
        game.EnemyChanged += (_, e) =>
        {
            Verify.True(ReferenceEquals(old, e.Previous));
            Verify.Equal(N(30), game.Player.Gold); changes++;
        };
        game.LoadProgress(path);
        Verify.Equal(1, changes); Verify.Equal(1, game.Victories);
    }

    [Check("Без выбранных противников бонусы не появляются")]
    public static void NotStarted()
    {
        var game = new GameSession(new JsonEnemySaver(), new PlayerSaver());
        int added = 0; game.BonusScene.ObjectAdded += (_, _) => added++;
        game.Update(20);
        Verify.Equal(0, added); Verify.Equal(0, game.BonusScene.Objects.Count);
    }

    [Check("Золотая сфера уведомляет о появлении и сборе и даёт награду один раз")]
    public static void GoldCollect()
    {
        using var temp = new Temp(); var game = Start(temp);
        CCollectable? added = null; int removed = 0;
        game.BonusScene.ObjectAdded += (sender, e) =>
        {
            Verify.True(ReferenceEquals(game.BonusScene, sender)); added = e.Sphere;
            Verify.True(game.BonusScene.Objects.Any(s => ReferenceEquals(s, e.Sphere)));
        };
        game.BonusScene.ObjectRemoved += (_, e) =>
        {
            Verify.True(ReferenceEquals(added, e.Sphere)); Verify.Equal(SceneRemovalReason.Collected, e.Reason);
            Verify.Equal(N(15), game.Player.Gold); removed++;
        };
        game.Update(2.5); Verify.True(added is CGoldBonus);
        Verify.True(game.TryCollectBonus(Center(added!)));
        Verify.True(!game.TryCollectBonus(Center(added!)));
        Verify.Equal(1, removed); Verify.Equal(N(100), game.CurrentEnemy!.CurrentLife);
    }

    [Check("Истёкшая боевая сфера исчезает по событию без награды")]
    public static void Expiration()
    {
        using var temp = new Temp(); var game = Start(temp);
        game.Update(2.5); var first = game.BonusScene.Objects.Single();
        var removed = new List<CControllerEventArgs>();
        game.BonusScene.ObjectRemoved += (_, e) => removed.Add(e);
        game.Update(6);
        Verify.Equal(SceneRemovalReason.Expired, removed.Single(e => ReferenceEquals(first, e.Sphere)).Reason);
        Verify.Equal(BigNumber.Zero, game.Player.Gold);
    }

    [Check("Двойной урон применяется при ударе и истекает по времени")]
    public static void DoubleDamage()
    {
        using var temp = new Temp(); var game = Start(temp, .8);
        game.Update(2.5); var boost = game.BonusScene.Objects.Single();
        Verify.True(boost is CDamageBooster && game.TryCollectBonus(Center(boost)));
        Verify.Equal(N(20), game.EffectiveDamage);
        game.Attack(); Verify.Equal(N(80), game.CurrentEnemy!.CurrentLife);
        game.Update(8); Verify.Equal(N(10), game.EffectiveDamage);
        game.Attack(); Verify.Equal(N(70), game.CurrentEnemy.CurrentLife);
    }

    [Check("Новая игра удаляет сферы и сбрасывает временное усиление")]
    public static void ResetBonuses()
    {
        using var temp = new Temp(); var game = Start(temp, .8);
        game.Update(2.5); game.TryCollectBonus(Center(game.BonusScene.Objects.Single()));
        game.Update(2.5);
        int removed = 0;
        game.BonusScene.ObjectRemoved += (_, e) => { Verify.Equal(SceneRemovalReason.Reset, e.Reason); removed++; };
        game.Restart();
        Verify.Equal(1, removed); Verify.Equal(0, game.ActiveEffects.Count);
        Verify.Equal(0, game.BonusScene.Objects.Count);
    }

    [Check("Уменьшение поля боя удаляет невидимую сферу")]
    public static void Resize()
    {
        using var temp = new Temp(); var game = Start(temp);
        game.Update(2.5); int removed = 0;
        game.BonusScene.ObjectRemoved += (_, e) => { Verify.Equal(SceneRemovalReason.Resized, e.Reason); removed++; };
        game.BonusScene.Resize(20, 20); game.Update(5);
        Verify.Equal(1, removed); Verify.Equal(0, game.BonusScene.Objects.Count);
    }

    [Check("Прогресс хранит базовый урон без временного множителя")]
    public static void ProgressIsBaseState()
    {
        using var temp = new Temp(); var game = Start(temp, .8);
        game.Update(2.5); game.TryCollectBonus(Center(game.BonusScene.Objects.Single()));
        string save = temp.FileAt("progress.json"); game.SaveProgress(save);
        Verify.Equal(N(10), new PlayerSaver().Load(save).Damage);
        game.LoadProgress(save); Verify.Equal(N(10), game.EffectiveDamage);
        Verify.Equal(0, game.ActiveEffects.Count);
    }

    [Check("Редкие и частые тики сохраняют одинаковую сцену боя")]
    public static void FrameRateIndependence()
    {
        using var oneDir = new Temp(); using var manyDir = new Temp();
        var one = Start(oneDir, random: new Random(42)); var many = Start(manyDir, random: new Random(42));
        one.Update(12.5); for (int i = 0; i < 125; i++) many.Update(.1);
        Verify.Equal(one.BonusScene.Objects.Count, many.BonusScene.Objects.Count);
        for (int i = 0; i < one.BonusScene.Objects.Count; i++)
        {
            var a = one.BonusScene.Objects[i]; var b = many.BonusScene.Objects[i];
            Verify.Equal(a.Title, b.Title); Verify.Near(a.Position.X, b.Position.X);
            Verify.Near(a.RemainingLifetime, b.RemainingLifetime);
        }
    }

    [Check("Ошибка загрузки сохраняет бой и не отправляет замену сцены")]
    public static void BadLoad()
    {
        using var temp = new Temp(); var game = Start(temp); game.Update(2.5);
        int notifications = 0; game.EnemyChanged += (_, _) => notifications++;
        game.BonusScene.ObjectRemoved += (_, _) => notifications++;
        string invalid = temp.FileAt("invalid.json"); File.WriteAllText(invalid, "[]");
        Verify.Throws<ArgumentException>(() => game.LoadTemplates(invalid));
        Verify.Equal(0, notifications); Verify.Equal(1, game.BonusScene.Objects.Count);
    }
}
