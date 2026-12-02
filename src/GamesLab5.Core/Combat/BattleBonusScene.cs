using GamesLab5.Core.Common;

namespace GamesLab5.Core.Combat;

/// <summary>Управляет только боевыми сферами; отображение подключается через SceneEvent.</summary>
public sealed class BattleBonusScene(Random random)
{
    private const double Interval = 2.5;
    private readonly List<BattleBonusSphere> spheres = new();
    private double elapsed;
    private double width = 620, height = 170;

    public event SceneEvent? ObjectAdded;
    public event SceneEvent? ObjectRemoved;
    public IReadOnlyList<BattleBonusSphere> Objects => spheres.AsReadOnly();

    public void Resize(double newWidth, double newHeight)
    {
        width = Guard.Positive(newWidth, nameof(newWidth));
        height = Guard.Positive(newHeight, nameof(newHeight));
        for (int i = spheres.Count - 1; i >= 0; i--)
            if (spheres[i].Position.X + spheres[i].Size > width || spheres[i].Position.Y + spheres[i].Size > height)
                RemoveAt(i, SceneRemovalReason.Resized);
    }

    internal void Update(double delta)
    {
        double remaining = Guard.Delta(delta);
        while (remaining > 0)
        {
            // Обрабатываем время жизни между появлениями, чтобы большой тик
            // не оставлял на сцене сферы, которые уже должны были исчезнуть.
            double step = Math.Min(remaining, Interval - elapsed);
            foreach (var sphere in spheres) sphere.Update(step);
            for (int i = spheres.Count - 1; i >= 0; i--)
                if (spheres[i].IsExpired) RemoveAt(i, SceneRemovalReason.Expired);
            remaining = Math.Max(0, remaining - step);
            elapsed += step;
            if (elapsed + 1e-9 >= Interval)
            {
                elapsed = 0;
                Spawn();
            }
        }
    }

    private void Spawn()
    {
        const double size = 46;
        if (spheres.Count >= 8 || width < size || height < size) return;
        var point = new ScenePoint(random.NextDouble() * (width - size), random.NextDouble() * (height - size));
        double life = 5 + random.NextDouble() * 2;
        BattleBonusSphere sphere = random.NextDouble() < .5
            ? new CGoldBonus(point, size, life) : new CDamageBooster(point, size, life);
        spheres.Add(sphere);
        ObjectAdded?.Invoke(this, new CControllerEventArgs(sphere));
    }

    internal bool TryCollect(GameSession game, ScenePoint point, out string message)
    {
        for (int i = spheres.Count - 1; i >= 0; i--)
        {
            var sphere = spheres[i];
            if (!sphere.TryCollect(game, point)) continue;
            message = $"{sphere.Title}: {sphere.Description}.";
            RemoveAt(i, SceneRemovalReason.Collected, message);
            return true;
        }
        message = "";
        return false;
    }

    internal void Reset()
    {
        elapsed = 0;
        for (int i = spheres.Count - 1; i >= 0; i--) RemoveAt(i, SceneRemovalReason.Reset);
    }
    private void RemoveAt(int index, SceneRemovalReason reason, string message = "")
    {
        var sphere = spheres[index];
        spheres.RemoveAt(index);
        ObjectRemoved?.Invoke(this, new CControllerEventArgs(sphere, reason, message));
    }
}
