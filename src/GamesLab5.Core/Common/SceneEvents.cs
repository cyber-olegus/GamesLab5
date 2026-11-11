using GamesLab5.Core.Collectables;

namespace GamesLab5.Core.Common;

public delegate void SceneEvent(object sender, CControllerEventArgs e);

public enum SceneRemovalReason { Collected, Expired, Resized, Reset, RoundEnded }

/// <summary>Данные сцены без зависимости от Canvas, Ellipse и WPF.</summary>
public sealed class CControllerEventArgs(CCollectable sphere, SceneRemovalReason? reason = null,
    string message = "", double pointsAwarded = 0) : EventArgs
{
    public CCollectable Sphere { get; } = sphere;
    public SceneRemovalReason? Reason { get; } = reason;
    public string Message { get; } = message;
    public double PointsAwarded { get; } = pointsAwarded;
}
