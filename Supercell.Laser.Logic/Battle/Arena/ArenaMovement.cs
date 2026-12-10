namespace Supercell.Laser.Logic.Battle.Arena;

// BublBrawl Character/TileMap collision rules adapted to V70's point-target inputs.
// Source license: ThirdParty/BublBrawl/COPYING.
public sealed partial class ArenaBattle
{
    public bool CanOccupy(double x, double y, int radius, bool projectile = false)
    {
        if (x < radius || y < radius || x > Width * 300 - radius || y > Height * 300 - radius) return false;
        int minX = Math.Max(0, (int)Math.Floor((x - radius) / 300));
        int maxX = Math.Min(Width - 1, (int)Math.Floor((x + radius) / 300));
        int minY = Math.Max(0, (int)Math.Floor((y - radius) / 300));
        int maxY = Math.Min(Height - 1, (int)Math.Floor((y + radius) / 300));
        for (int ty = minY; ty <= maxY; ty++)
        for (int tx = minX; tx <= maxX; tx++)
        {
            if (!ArenaData.Tile(Map.rows[ty][tx]).Flag(projectile ? "BlocksProjectiles" : "BlocksMovement")) continue;
            double dx = x - Math.Clamp(x, tx * 300, (tx + 1) * 300);
            double dy = y - Math.Clamp(y, ty * 300, (ty + 1) * 300);
            if (radius == 0 || dx * dx + dy * dy < (long)radius * radius) return false;
        }
        return true;
    }

    void Move(ArenaHero h)
    {
        h.MovementBlocked = false;
        if (!h.Moving) return;
        int dx = h.TargetX - h.X, dy = h.TargetY - h.Y;
        double distance = Math.Sqrt(DistanceSquared(dx, dy));
        if (distance == 0) { h.Moving = false; return; }
        int startX = h.X, startY = h.Y;
        double step = Math.Min(distance, MovementSpeed(h) / (double)TickRate);
        int steps = Math.Max(1, (int)Math.Ceiling(step / 25));
        double x = h.X, y = h.Y;
        for (int i = 0; i < steps; i++)
        {
            double nx = x + dx * step / distance / steps, ny = y + dy * step / distance / steps;
            if (CanOccupy(nx, ny, h.CollisionRadius)) { x = nx; y = ny; }
            else
            {
                // Slide along a blocking tile. A held target survives obstruction.
                if (CanOccupy(nx, y, h.CollisionRadius)) x = nx;
                if (CanOccupy(x, ny, h.CollisionRadius)) y = ny;
            }
        }
        int roundedX = (int)Math.Round(x), roundedY = (int)Math.Round(y);
        if (CanOccupy(roundedX, roundedY, h.CollisionRadius)) { h.X = roundedX; h.Y = roundedY; }
        h.MoveAngle = Angle(dy, dx);
        if (Tick >= h.AttackUntil) h.Angle = h.AttackAngle = h.MoveAngle;
        h.MovementBlocked = h.X == startX && h.Y == startY;
        h.Moving = h.X != h.TargetX || h.Y != h.TargetY;
    }
}
