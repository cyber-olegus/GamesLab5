using GamesLab5.Core.Collectables;
using GamesLab5.Core.Common;
using GamesLab5.Core.Numbers;

namespace GamesLab5.Core.Combat;

public abstract class BattleBonusSphere : CCollectable
{
    protected BattleBonusSphere(ScenePoint point, double size, double lifetime)
        : base(point, size, lifetime) { }

    internal abstract bool TryCollect(GameSession game, ScenePoint point);
}

public sealed class CGoldBonus : BattleBonusSphere
{
    public BigNumber Reward { get; } = new(15);
    public CGoldBonus(ScenePoint point, double size, double lifetime) : base(point, size, lifetime) { }
    public override string Title => "Золотая сфера";
    public override string Color => "#D99B09";
    public override string Label => "G";
    public override string Description => $"Мгновенно +{Reward} золота";
    internal override bool TryCollect(GameSession game, ScenePoint point) =>
        Activate(point, () => game.AwardBonusGold(Reward));
}

public sealed class CDamageBooster : BattleBonusSphere
{
    public CDamageBooster(ScenePoint point, double size, double lifetime) : base(point, size, lifetime) { }
    public override string Title => "Двойной урон";
    public override string Color => "#DC3939";
    public override string Label => "×2";
    public override string Description => "Урон ×2 на 8 секунд";
    internal override bool TryCollect(GameSession game, ScenePoint point) =>
        Activate(point, () => game.AddDamageBoost(2, 8, Title));
}
