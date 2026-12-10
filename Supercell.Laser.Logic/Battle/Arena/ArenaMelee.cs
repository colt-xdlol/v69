namespace Supercell.Laser.Logic.Battle.Arena;

// Weapons without a projectile, ported from ZeroBrawl v53:
// Character.RapidFireMeleeAttack (swing) and Skill.Activate's AreaEffectObject
// branch (area around the attacker: Driller, Reviver, Domain, Fish Tank, Daredevil).
public sealed partial class ArenaBattle
{
    // Hits each enemy within range + its radius, inside the spread cone (ten
    // degrees of slack beyond one tile, any angle within it) and in sight
    // unless MeleeAttackPiercesEnvironment.
    void Melee(ArenaHero h, Volley swing)
    {
        double half = Math.Max(0, swing.Skill.Number("Spread")) * .008 / 2;
        bool piercing = swing.Skill.Flag("MeleeAttackPiercesEnvironment");
        foreach (var e in Heroes.Where(e => e.Team != h.Team && e.Hp > 0 && e.Connected).ToArray())
        {
            double dx = e.X - h.X, dy = e.Y - h.Y, distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance > swing.Range + e.CollisionRadius) continue;
            double difference = Math.Abs(Math.IEEERemainder(Math.Atan2(dy, dx) - swing.Direction, 2 * Math.PI));
            if (distance > 300 && difference > half + 10 * Math.PI / 180) continue;
            if (!piercing && !ClearShot(h.X, h.Y, e.X, e.Y)) continue;
            Damage(e, swing.Damage, h, swing.Ulti);
        }
    }

    // An area effect centred on the attacker, resolved like a projectile's.
    void SelfArea(ArenaHero h, Volley shot)
    {
        var carrier = new ArenaProjectile { Owner = h, Data = shot.Skill, X = h.X, Y = h.Y, Damage = shot.Damage,
            Ulti = shot.Ulti, TravelRange = 1 };
        SpawnArea(carrier, shot.Area!.Value);
    }
}
