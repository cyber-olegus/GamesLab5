using GamesLab5.Core.Collectables;
using GamesLab5.Core.Common;

namespace GamesLab5.Core.Timed;

public abstract class TimedCollectable : CCollectable
{
    protected TimedCollectable(ScenePoint point, double size, double lifetime)
        : base(point, size, lifetime) { }

    public abstract bool OnClick(TimedPlayer player, CController controller, ScenePoint mousePosition);
}
