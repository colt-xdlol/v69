namespace Supercell.Laser.Logic.Battle.Arena;

// area_effects_logic: one-shot explosions (Type=Damage) and lingering
// damage/heal zones (Dot/Hot). Areas are server-side only; the client shows the
// projectile's own end effect.
public sealed class ArenaArea
{
    public ArenaHero Owner;
    public ArenaRow Data;
    public ArenaProjectile Projectile;
    public int X, Y, Radius, Damage, NextTick, Ends, Interval;
    public bool Heal;
}

public sealed partial class ArenaBattle
{
    public readonly List<ArenaArea> Areas = new();
    const int MaxAreas = 128;

    void SpawnArea(ArenaProjectile p, ArenaRow data)
    {
        if (p.Owner == null || Areas.Count >= MaxAreas) return;
        int radius = Math.Clamp(data.Number("Radius", 300), 50, 3000);
        string type = data["Type"];
        if (type == "HealAndDamage")
            foreach (var ally in Heroes.Where(a => a.Hp > 0 && a.Connected && a.Team == p.Owner.Team).ToArray())
            {
                long reach = radius + ally.CollisionRadius;
                if (DistanceSquared(ally.X - p.X, ally.Y - p.Y) <= reach * reach) Heal(ally, p.Damage);
            }
        if (type is not ("Dot" or "Hot"))
        {
            // Explosion: every enemy inside the blast takes the projectile damage once.
            foreach (var h in Heroes.Where(h => h.Hp > 0 && h.Connected && h.Team != p.Owner.Team).ToArray())
            {
                long reach = radius + h.CollisionRadius;
                if (DistanceSquared(h.X - p.X, h.Y - p.Y) <= reach * reach) AreaHit(p, data, h, p.Damage);
            }
            return;
        }
        int interval = Math.Max(1, Ticks(Math.Max(data.Number("StatusEffectTickInterval"), data.Number("ActionsTickInterval")) is > 0 and var ms ? ms : 1000));
        Areas.Add(new() { Owner = p.Owner, Data = data, Projectile = p, X = p.X, Y = p.Y, Radius = radius, Damage = p.Damage,
            Interval = interval, Heal = type == "Hot", Ends = Tick + Ticks(Math.Max(50, data.Number("TimeMs", 1000))),
            NextTick = Tick + (data.Flag("DelayFirstTick") ? interval : 0) });
    }

    void AreaHit(ArenaProjectile p, ArenaRow data, ArenaHero target, int damage)
    {
        ProjectileHit(p, target, p.TravelRange, damage);
        if (target.Hp <= 0) return;
        ApplyStatus(target, p.Owner, data["StatusEffectEnemy"]);
        int stun = data.Number("StunTicks");
        if (stun > 0 && !HasStatus(target, "CcImmunity"))
        {
            target.StunnedUntil = Math.Max(target.StunnedUntil, Tick + stun);
            volleys.RemoveAll(v => v.Owner == target);
        }
    }

    void TickAreas()
    {
        foreach (var area in Areas.ToArray())
        {
            if (Tick >= area.Ends || area.Owner.Hp <= 0 && area.Data.Flag("CancelOnSourceDeath")) { Areas.Remove(area); continue; }
            if (Tick < area.NextTick) continue;
            area.NextTick = Tick + area.Interval;
            foreach (var h in Heroes.Where(h => h.Hp > 0 && h.Connected && (area.Heal ? h.Team == area.Owner.Team : h.Team != area.Owner.Team)).ToArray())
            {
                long reach = area.Radius + h.CollisionRadius;
                if (DistanceSquared(h.X - area.X, h.Y - area.Y) > reach * reach) continue;
                if (area.Heal) Heal(h, area.Damage);
                else AreaHit(area.Projectile, area.Data, h, area.Damage);
            }
        }
    }
}
