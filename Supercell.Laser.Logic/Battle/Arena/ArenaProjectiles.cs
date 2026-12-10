namespace Supercell.Laser.Logic.Battle.Arena;

// Adapted from BublBrawl Projectile: radius + CollisionRadius, ignored targets,
// PiercesCharacters and PassesEnvironment. Special abilities keep separate rules.
// Indirect (thrown) projectiles ignore heroes in flight and resolve on landing.
// Source license: ThirdParty/BublBrawl/COPYING.
public sealed partial class ArenaBattle
{
    static double? HitFraction(double x, double y, double nx, double ny, ArenaHero hero, int radius)
    {
        double dx = nx - x, dy = ny - y, ox = x - hero.X, oy = y - hero.Y;
        double c = ox * ox + oy * oy - (double)radius * radius;
        if (c <= 0) return 0;
        double a = dx * dx + dy * dy;
        if (a == 0) return null;
        double b = 2 * (ox * dx + oy * dy), discriminant = b * b - 4 * a * c;
        if (discriminant < 0) return null;
        double t = (-b - Math.Sqrt(discriminant)) / (2 * a);
        return t >= 0 && t <= 1 ? t : null;
    }

    // An explosion area replaces the direct hit damage (Brock, Dynamike).
    static bool Explodes(ArenaProjectile p) => p.Area is { } area && area["Type"] is not ("Dot" or "Hot");

    void Bullets()
    {
        List<ArenaProjectile> keep = new();
        foreach (var p in Projectiles)
        {
            if (p.Ended >= 0) { if (Tick - p.Ended < 2) keep.Add(p); continue; }
            if (double.IsNaN(p.PreciseX)) { p.PreciseX = p.X; p.PreciseY = p.Y; }
            double speed = Math.Sqrt(p.Dx * p.Dx + p.Dy * p.Dy);
            if (speed <= 0 || p.Remaining <= 0) { p.State = 1; p.Ended = Tick; Land(p, null); keep.Add(p); continue; }
            double length = Math.Min(p.Remaining, speed);
            int steps = Math.Max(1, (int)Math.Ceiling(length / 25));
            int radius = Math.Clamp(p.Data.Number("Radius"), 0, 1000);
            bool indirect = p.Data.Flag("Indirect");
            bool passesWalls = indirect || p.Data.Flag("PassesEnvironment") || p.Data.Flag("PiercesEnvironment") ||
                p.Data.Flag("PiercesEnvironmentLikeButter");
            bool piercing = p.Data.Flag("PiercesCharacters");
            int repeatDelay = Math.Max(0, p.Data.Number("DamagesConstantlyTickDelay"));
            double travelled = 0;
            ArenaHero direct = null;
            for (int step = 0; step < steps; step++)
            {
                double x = p.PreciseX, y = p.PreciseY;
                double nx = x + p.Dx / speed * length / steps, ny = y + p.Dy / speed * length / steps;
                if (nx < 0 || ny < 0 || nx >= Width * 300 || ny >= Height * 300 ||
                    !passesWalls && !CanOccupy(nx, ny, radius, projectile: true))
                {
                    // Stop at the last free point along this substep so area effects
                    // land against the wall rather than one entire step behind it.
                    double low = 0, high = 1;
                    for (int j = 0; j < 8; j++)
                    {
                        double mid = (low + high) / 2;
                        double px = x + (nx - x) * mid, py = y + (ny - y) * mid;
                        if (px >= 0 && py >= 0 && px < Width * 300 && py < Height * 300 &&
                            (passesWalls || CanOccupy(px, py, radius, projectile: true))) low = mid;
                        else high = mid;
                    }
                    p.PreciseX = x + (nx - x) * low;
                    p.PreciseY = y + (ny - y) * low;
                    travelled += length / steps * low;
                    p.State = 1;
                    break;
                }
                double fraction = 1;
                if (!indirect)
                {
                    var hits = Heroes.Where(h => h.Hp > 0 && h.Connected && h.Team != p.Owner.Team &&
                            (!p.Hits.Contains(h.Index) || repeatDelay > 0 && Tick >= p.NextHit.GetValueOrDefault(h.Index)))
                        .Select(h => (Hero: h, Fraction: HitFraction(x, y, nx, ny, h, radius + h.CollisionRadius)))
                        .Where(hit => hit.Fraction.HasValue).OrderBy(hit => hit.Fraction.Value).ThenBy(hit => hit.Hero.Index).ToArray();
                    foreach (var hit in hits)
                    {
                        if (!Explodes(p)) ProjectileHit(p, hit.Hero, travelled + length / steps * hit.Fraction.Value);
                        p.Hits.Add(hit.Hero.Index);
                        if (repeatDelay > 0) p.NextHit[hit.Hero.Index] = Tick + repeatDelay;
                        if (!piercing || Explodes(p)) { fraction = hit.Fraction.Value; p.State = 2; direct = hit.Hero; break; }
                    }
                }
                p.PreciseX = x + (nx - x) * fraction; p.PreciseY = y + (ny - y) * fraction;
                travelled += length / steps * fraction;
                if (p.State != 0) break;
            }
            p.X = (int)Math.Round(p.PreciseX); p.Y = (int)Math.Round(p.PreciseY);
            p.Remaining = Math.Max(0, p.Remaining - travelled);
            p.Total = Math.Clamp((int)(1000 * (1 - p.Remaining / Math.Max(1, p.TravelRange))), 0, 1000);
            if (p.Remaining < .000001 || p.State != 0)
            {
                p.Ended = Tick; if (p.State == 0) p.State = 1;
                Land(p, direct);
            }
            keep.Add(p);
        }
        Projectiles = keep;
    }

    // Resolves the end of a projectile's flight: spawn its area effect, or for a
    // thrown projectile without one, damage the heroes it lands on.
    void Land(ArenaProjectile p, ArenaHero direct)
    {
        if (p.Area is { } area) { SpawnArea(p, area); return; }
        if (!p.Data.Flag("Indirect") || p.Owner == null) return;
        int radius = Math.Max(150, p.Data.Number("Radius"));
        foreach (var h in Heroes.Where(h => h.Hp > 0 && h.Connected && h.Team != p.Owner.Team).ToArray())
        {
            long reach = radius + h.CollisionRadius;
            if (DistanceSquared(h.X - p.X, h.Y - p.Y) <= reach * reach) ProjectileHit(p, h, p.TravelRange);
        }
    }
}
