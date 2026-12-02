using GamesLab5.Core.Common;
using GamesLab5.Core.Numbers;
using GamesLab5.Core.Persistence;
using GamesLab5.Core.Player;
using GamesLab5.Core.Templates;

namespace GamesLab5.Core.Combat;

/// <summary>Управляет боем и сохранениями; WPF получает уведомления о результатах.</summary>
public sealed class GameSession
{
    private readonly ISaveList<List<CEnemyTemplate>> templateSaver;
    private readonly ISaveList<PlayerProgress> playerSaver;
    private readonly Random random;
    private readonly BonusEffects effects = new();
    private EnemyPool? pool;

    public event EnemySceneEvent? EnemyChanged;
    public event EnemyDamageEvent? EnemyDamaged;
    public event EventHandler? StateChanged;

    public CPlayer Player { get; private set; } = new();
    public IEnemy? CurrentEnemy { get; private set; }
    public BattleBonusScene BonusScene { get; }
    public IReadOnlyList<TimedEffect> ActiveEffects => effects.Active;
    public int Victories { get; private set; }
    public int TemplateCount => pool?.Count ?? 0;
    public bool IsStarted => pool is not null;
    public string? TemplateFile { get; private set; }
    public string LastAction { get; private set; } = "Откройте JSON с противниками.";
    public BigNumber EffectiveDamage
    {
        get
        {
            BigNumber damage = Player.DealDamage();
            foreach (var effect in ActiveEffects) damage *= effect.Multiplier;
            return damage;
        }
    }

    public GameSession(ISaveList<List<CEnemyTemplate>> templateSaver, ISaveList<PlayerProgress> playerSaver, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(templateSaver);
        ArgumentNullException.ThrowIfNull(playerSaver);
        this.templateSaver = templateSaver; this.playerSaver = playerSaver; this.random = random ?? new Random();
        BonusScene = new BattleBonusScene(this.random);
    }

    public void LoadTemplates(string path)
    {
        var candidate = new EnemyPool(templateSaver.Load(path));
        IEnemy first = Spawn(candidate, 0);
        pool = candidate; TemplateFile = path; Player = new(); Victories = 0;
        LastAction = $"Новая игра. Загружено шаблонов: {TemplateCount}.";
        ResetBonuses(); ReplaceEnemy(first); NotifyState();
    }
    public void Restart()
    {
        IEnemy first = Spawn(RequirePool(), 0);
        Player = new(); Victories = 0; LastAction = "Игра начата заново.";
        ResetBonuses(); ReplaceEnemy(first); NotifyState();
    }
    public bool Attack()
    {
        if (CurrentEnemy is null || pool is null) return false;
        if (Victories == int.MaxValue) throw new InvalidOperationException("Достигнут предел счётчика побед.");
        HitResult hit = CurrentEnemy.TakeDamage(EffectiveDamage);
        LastAction = hit.Message;
        if (hit.DefeatedNow)
        {
            int count = Victories + 1;
            IEnemy next = Spawn(pool, count);
            Player.AddGold(hit.GoldReward); Victories = count;
            ReplaceEnemy(next);
        }
        NotifyState();
        return true;
    }

    public void Update(double delta)
    {
        Guard.Delta(delta);
        if (!IsStarted) return;
        bool hadEffects = ActiveEffects.Count > 0;
        effects.Update(delta);
        BonusScene.Update(delta);
        if (hadEffects) NotifyState(); // В том числе последний тик, когда эффект исчезает.
    }

    public bool TryCollectBonus(ScenePoint point)
    {
        if (!IsStarted || !BonusScene.TryCollect(this, point, out string message)) return false;
        LastAction = message;
        NotifyState();
        return true;
    }

    internal void AwardBonusGold(BigNumber amount) => Player.AddGold(amount);
    internal void AddDamageBoost(double multiplier, double seconds, string name) =>
        effects.Add(EffectKind.Damage, multiplier, seconds, name);

    public bool TryUpgrade()
    {
        bool success = IsStarted && Player.TryUpgrade();
        LastAction = success ? "Урон улучшен." : "Улучшение сейчас недоступно.";
        NotifyState();
        return success;
    }
    public void SaveProgress(string path)
    {
        RequirePool();
        if (TemplateFile is not null && string.Equals(Path.GetFullPath(path), Path.GetFullPath(TemplateFile), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Выберите отдельный файл для прогресса игрока, чтобы сохранить список противников.");
        playerSaver.Save(Player.Snapshot(Victories), path);
        LastAction = $"Прогресс сохранён: {Path.GetFileName(path)}.";
        NotifyState();
    }
    public void LoadProgress(string path)
    {
        EnemyPool current = RequirePool();
        PlayerProgress progress = playerSaver.Load(path);
        CPlayer restored = CPlayer.Restore(progress);
        IEnemy next = Spawn(current, progress.Victories);
        Player = restored; Victories = progress.Victories;
        LastAction = "Прогресс восстановлен. Появился новый противник.";
        ResetBonuses(); ReplaceEnemy(next); NotifyState();
    }

    private void ReplaceEnemy(IEnemy next)
    {
        IEnemy? previous = CurrentEnemy;
        if (previous is not null) previous.Damaged -= ForwardDamage;
        CurrentEnemy = next;
        next.Damaged += ForwardDamage;
        EnemyChanged?.Invoke(this, new EnemyChangedEventArgs(previous, next));
    }
    private void ForwardDamage(object sender, EnemyDamagedEventArgs e) => EnemyDamaged?.Invoke(this, e);
    private void NotifyState() => StateChanged?.Invoke(this, EventArgs.Empty);
    private void ResetBonuses() { effects.Clear(); BonusScene.Reset(); }
    private EnemyPool RequirePool() => pool ?? throw new InvalidOperationException("Сначала откройте список противников.");
    private IEnemy Spawn(EnemyPool source, int victories) => EnemyFactory.Create(source.Select(random.NextDouble()), victories, random);
}
