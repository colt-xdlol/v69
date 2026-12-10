namespace Supercell.Laser.Logic.Battle.Arena;

// Server bots: keep the weapon's effective range, strafe while in range,
// retreat when low, avoid the Showdown gas, need line of sight for direct
// weapons and use their super when it is charged.
public sealed partial class ArenaBattle
{
    // Projectile line of sight between two points (thrown weapons ignore walls).
    public bool ClearShot(int x, int y, int tx, int ty)
    {
        double dx = tx - x, dy = ty - y, length = Math.Sqrt(dx * dx + dy * dy);
        int steps = Math.Max(1, (int)Math.Ceiling(length / 100));
        for (int i = 1; i < steps; i++)
            if (!Open((int)(x + dx * i / steps), (int)(y + dy * i / steps), projectile: true)) return false;
        return true;
    }

    static bool ThrowsOverWalls(ArenaRow skill) => SkillProjectile(skill) is { } p &&
        (p.Flag("Indirect") || p.Flag("PassesEnvironment") || p.Flag("PiercesEnvironment"));

    const int ShowdownAggro = 3000;

    // Deterministic roaming point inside the safe area, changing every 6 seconds.
    (int X, int Y) Waypoint(ArenaHero h)
    {
        uint seed = (uint)(h.Index * 73856093) ^ (uint)(Tick / 120 * 19349663) ^ (uint)Location;
        seed ^= seed >> 13; seed *= 0x5bd1e995; seed ^= seed >> 15;
        int margin = GasInset() + 600;
        int spanX = Math.Max(1, Width * 300 - 2 * margin), spanY = Math.Max(1, Height * 300 - 2 * margin);
        return (margin + (int)(seed % (uint)spanX), margin + (int)(seed / (uint)spanX % (uint)spanY));
    }

    void Bot(ArenaHero h)
    {
        if (h.Charging) return;
        var target = Heroes.Where(e => e.Team != h.Team && e.Hp > 0 && e.Connected)
            .OrderBy(e => DistanceSquared(e.X - h.X, e.Y - h.Y)).FirstOrDefault();
        if (target == null) { h.Moving = false; return; }
        int dx = target.X - h.X, dy = target.Y - h.Y;
        double distance = Math.Max(1, Math.Sqrt(DistanceSquared(dx, dy)));
        int range = SkillRange(h.Weapon);
        bool sight = ThrowsOverWalls(h.Weapon) || ClearShot(h.X, h.Y, target.X, target.Y);
        int side = (Tick / 40 + h.Index) % 2 == 0 ? 1 : -1;

        // Re-plan movement four times a second, staggered between bots.
        if ((Tick + h.Index) % 5 == 0 || !h.Moving)
        {
            double ux = dx / distance, uy = dy / distance, mx, my;
            if (InGas(h.X, h.Y, 300))
            {
                double cx = Width * 150 - h.X, cy = Height * 150 - h.Y, c = Math.Max(1, Math.Sqrt(cx * cx + cy * cy));
                mx = cx / c; my = cy / c;
            }
            else if (Variation == 6 && distance > Math.Max(range + 900, ShowdownAggro))
            {
                // Showdown bots roam the safe area until an enemy comes close.
                var (wx, wy) = Waypoint(h);
                double cx = wx - h.X, cy = wy - h.Y, c = Math.Sqrt(cx * cx + cy * cy);
                if (c < 150) { h.Moving = false; return; }
                mx = cx / c; my = cy / c;
            }
            else if (h.Hp * 100 < h.MaxHp * 30 && distance < range * 1.2) { mx = -ux; my = -uy; }
            else if (distance > range * .75 || !sight) { mx = ux; my = uy; }
            else { mx = -uy * side; my = ux * side; } // Strafe around the target.
            if (h.MovementBlocked) (mx, my) = (-my * side, mx * side);
            h.TargetX = Math.Clamp((int)(h.X + mx * 600), 150, Width * 300 - 150);
            h.TargetY = Math.Clamp((int)(h.Y + my * 600), 150, Height * 300 - 150);
            h.Moving = true;
        }

        var aim = new ArenaInput(0, 0, 0, 0, true, 1000000 + target.Index);
        if (h.UltiReady && h.Ultimate is { } ult && (Tick + h.Index) % 10 == 0 &&
            distance <= SkillRange(ult) + target.CollisionRadius && (sight || ThrowsOverWalls(ult)) && Super(h, aim))
            return;
        // Fire only inside the weapon range, with a small reaction delay.
        if (sight && distance <= range + target.CollisionRadius && (Tick + h.Index) % 3 == 0)
            Attack(h, aim);
    }
}
