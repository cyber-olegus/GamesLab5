using GamesLab5.Core.Numbers;

namespace GamesLab5.Core.Combat;

public delegate void EnemyDamageEvent(object sender, EnemyDamagedEventArgs e);
public delegate void EnemySceneEvent(object sender, EnemyChangedEventArgs e);

public sealed class EnemyDamagedEventArgs(IEnemy enemy, HitResult hit) : EventArgs
{
    public IEnemy Enemy { get; } = enemy;
    public HitResult Hit { get; } = hit;
    public BigNumber CurrentLife { get; } = enemy.CurrentLife;
    public BigNumber BaseLife { get; } = enemy.BaseLife;
    public string Details { get; } = enemy.Details;
}
public sealed class EnemyChangedEventArgs(IEnemy? previous, IEnemy current) : EventArgs
{
    public IEnemy? Previous { get; } = previous;
    public IEnemy Current { get; } = current;
}
