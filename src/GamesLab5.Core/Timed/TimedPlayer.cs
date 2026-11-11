using GamesLab5.Core.Common;

namespace GamesLab5.Core.Timed;

public sealed class TimedPlayer
{
    public double Points { get; private set; }
    public CCountdownTimer ClickTimer { get; } = new();
    public BonusEffects Effects { get; } = new();
    public double EffectiveCooldown => Math.Max(.08, .8 * Effects.Multiplier(EffectKind.Cooldown));

    public void AddPoints(double points)
    {
        Guard.Delta(points);
        Points += points;
    }
    public bool TryBeginClick()
    {
        if (!ClickTimer.IsReady) return false;
        ClickTimer.Start(EffectiveCooldown);
        return true;
    }
    public void Update(double delta)
    {
        ClickTimer.Update(delta);
        Effects.Update(delta);
    }
}
