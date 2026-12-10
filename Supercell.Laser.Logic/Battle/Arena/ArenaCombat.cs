namespace Supercell.Laser.Logic.Battle.Arena;

// Adapted from BublBrawl: Battle/Component/Skill.cs and
// Battle/Objects/Character.cs (TriggerRapidFire, TickHeals, GetRegeneratePerSecond).
// Source license: ThirdParty/BublBrawl/COPYING.
public sealed partial class ArenaBattle
{
    // A scheduled attack step: a projectile, or for weapons without one (ported
    // from ZeroBrawl v53 Skill/Character) a melee swing or an area around the owner.
    sealed record Volley(ArenaHero Owner, ArenaRow? Projectile, int Due, double Direction, int Damage, int Range,
        bool Ulti, ArenaRow? Area, ArenaRow Skill = default);
    readonly List<Volley> volleys = new();
    const int MaxProjectiles = 256;

    bool Disabled(ArenaHero h) => Tick < h.StunnedUntil || HasStatus(h, "FullStun") || HasStatus(h, "Stasis");

    static int SkillRange(ArenaRow skill) => Math.Max(100, skill.Number("CastingRange", 23) * 100);

    static ArenaRow? SkillProjectile(ArenaRow skill)
    {
        string name = skill["Projectile"];
        if (name == "") name = skill["Projectiles"].Split(';')[0];
        return name == "" ? null : ArenaData.Named("projectiles_logic", name);
    }

    static ArenaRow? AreaEffect(ArenaRow projectile)
    {
        string name = projectile["SpawnAreaEffectObject"];
        return name == "" ? null : ArenaData.Named("area_effects_logic", name);
    }

    // Aim vector from the input: an explicit stick vector, or the auto-aim target.
    (int X, int Y)? Aim(ArenaHero h, ArenaInput input)
    {
        int dx = input.X, dy = input.Y;
        if (input.AutoAttack)
        {
            var enemies = Heroes.Where(e => e.Team != h.Team && e.Hp > 0 && e.Connected).ToArray();
            var target = enemies.FirstOrDefault(e => 1000000 + e.Index == input.Target) ??
                enemies.OrderBy(e => DistanceSquared(e.X - h.X, e.Y - h.Y)).FirstOrDefault();
            if (target == null) return null;
            dx = target.X - h.X; dy = target.Y - h.Y;
        }
        return dx == 0 && dy == 0 ? null : (dx, dy);
    }

    static ArenaRow? SkillArea(ArenaRow skill)
    {
        string name = skill["AreaEffectObject"];
        return name == "" ? null : ArenaData.Named("area_effects_logic", name);
    }

    // Weapon dispatch by BehaviorType (ZeroBrawl Skill.Activate): projectiles,
    // melee and self areas share Fire; dashes reuse the charge super movement.
    bool UseWeapon(ArenaHero h, ArenaInput input) => h.Weapon["BehaviorType"] switch
    {
        "Attack" or "RapidFireArea" => Fire(h, h.Weapon, input, false) && SelfStatuses(h, h.Weapon),
        "Charge" => StartCharge(h, h.Weapon, input),
        "StatusEffect" => SelfStatus(h, h.Weapon),
        _ => false,
    };

    // ActivationSelfStatusEffects that accompany an attack (Daredevil speed-up).
    bool SelfStatuses(ArenaHero h, ArenaRow skill)
    {
        foreach (var name in skill["ActivationSelfStatusEffects"].Split(';', StringSplitOptions.RemoveEmptyEntries))
            ApplyStatus(h, h, name);
        return true;
    }

    void Attack(ArenaHero h, ArenaInput input)
    {
        if (h.Charging || Disabled(h)) return;
        if (h.Cooldown > Tick || h.AmmoCharge < 1000) return;
        if (!UseWeapon(h, input)) return;
        h.ProtectedUntil = 0; // Attacking ends spawn protection.
        h.Cooldown = h.AttackUntil + (Math.Max(0, h.Weapon.Number("Cooldown", 250)) + 49) / 50;
        h.AmmoCharge -= 1000;
        h.ReloadTick = h.Cooldown;
        h.ReloadRemainder = 0;
    }

    // Schedules the timed volleys of an Attack skill. Shared by weapon and super.
    bool Fire(ArenaHero h, ArenaRow skill, ArenaInput input, bool ulti)
    {
        var projectile = SkillProjectile(skill);
        var selfArea = projectile == null ? SkillArea(skill) : null;
        if (projectile == null && selfArea == null && skill.Number("Damage") <= 0) return false;
        if (Aim(h, input) is not { } vector) return false;
        var (dx, dy) = vector;

        int interval = Math.Max(50, skill.Number("MsBetweenAttacks", 100));
        int active = Math.Max(0, skill.Number("ActiveTime"));
        int casting = Math.Max(0, skill.Number("CastingTime"));
        // BublBrawl uses ActiveTime / MsBetweenAttacks volleys, with at least one.
        int count = Math.Clamp(active / interval, 1, 32);
        int bullets = Math.Clamp(skill.Number("NumBulletsInOneAttack", 1), 1, 32);
        if (Projectiles.Count + volleys.Count + count * bullets > MaxProjectiles) return false;
        int firstDelay = casting + (skill.Flag("ExecuteFirstAttackImmediately") ? 0 : interval);
        int lastDelay = firstDelay + (count - 1) * interval;
        double aim = Math.Atan2(dy, dx);
        double spread = Math.Max(0, skill.Number("Spread")) * .008; // WeaponSpreadToAngleRad.
        int range = SkillRange(skill);
        // Thrown projectiles land at the aimed point rather than the maximum range.
        if (projectile is { } thrown && thrown.Flag("Indirect"))
            range = Math.Clamp((int)Math.Sqrt(DistanceSquared(dx, dy)), Math.Min(300, range), range);
        int damage = Math.Max(0, skill.Number("Damage", ulti ? 0 : 300));
        if (selfArea is { } own && damage <= 0) damage = Math.Max(0, own.Number("Damage"));
        var area = projectile is { } shot ? AreaEffect(shot) : selfArea;
        string pattern = skill["AttackPattern"];
        for (int volley = 0; volley < count; volley++)
        for (int bullet = 0; bullet < bullets; bullet++)
        {
            // Swipe weapons sweep over the burst; shotgun pellets spread symmetrically.
            double offset = bullets > 1 ? (double)bullet / (bullets - 1) - .5
                : pattern == "Swipe" && count > 1 ? (double)volley / (count - 1) - .5 : 0;
            int delay = firstDelay + volley * interval;
            volleys.Add(new(h, projectile, Tick + (delay == 0 ? 0 : Ticks(delay)), aim + offset * spread, damage, range, ulti, area, skill));
        }
        h.Angle = h.AttackAngle = Angle(dy, dx);
        h.LastAttack = Tick; h.AttackAge = 0;
        h.AttackUntil = Tick + Ticks(Math.Max(casting + active, lastDelay + 50));
        return true;
    }

    void FireVolleys()
    {
        // Emit from the owner's current position when each shot is due. Pending
        // shots never appear in the V70 object list before their actual creation.
        foreach (var shot in volleys.Where(v => v.Due <= Tick).ToArray())
        {
            volleys.Remove(shot);
            var h = shot.Owner;
            if (h.Hp <= 0 || !h.Connected || Disabled(h)) continue;
            if (shot.Projectile is not { } data)
            {
                if (shot.Area is { } area) SelfArea(h, shot);
                else Melee(h, shot);
                continue;
            }
            double speed = Math.Max(1, data.Number("Speed", 3100)) / (double)TickRate;
            Projectiles.Add(new() { Index = NextObject++, Owner = h, Data = data, X = h.X, Y = h.Y,
                PreciseX = h.X, PreciseY = h.Y, Dx = Math.Cos(shot.Direction) * speed, Dy = Math.Sin(shot.Direction) * speed,
                Remaining = shot.Range, TravelRange = shot.Range, Damage = shot.Damage, Ulti = shot.Ulti, Area = shot.Area,
                Angle = Angle(Math.Sin(shot.Direction), Math.Cos(shot.Direction)) });
        }
    }

    void TickVitals(ArenaHero h)
    {
        h.AttackAge = h.LastAttack < 0 ? 63 : Math.Clamp(Tick - h.LastAttack, 0, 63);
        int maxCharge = Math.Max(1, h.Weapon.Number("MaxCharge", 3)) * 1000;
        if (h.AmmoCharge < maxCharge && Tick >= h.ReloadTick)
        {
            // Skill.Charge uses thousandths of a shot. Carry the division remainder
            // so a 1500 ms reload remains exactly 1500 ms at the 50 ms tick rate.
            int recharge = Math.Max(50, h.Weapon.Number("RechargeTime", 1500));
            h.ReloadRemainder += 1000 * 50;
            h.AmmoCharge = Math.Min(maxCharge, h.AmmoCharge + h.ReloadRemainder / recharge);
            h.ReloadRemainder %= recharge;
            if (h.AmmoCharge == maxCharge) h.ReloadRemainder = 0;
        }
        // Both attacking and taking damage delay natural regeneration by 3 seconds.
        int blockedAt = Math.Max(h.LastDamage, h.LastAttack);
        if (h.Hp < h.MaxHp && blockedAt >= 0 && Tick >= blockedAt + 60 && Tick >= h.LastHeal + 20)
        {
            Heal(h, Math.Max(1, 13 * h.MaxHp / 100));
            h.LastHeal = Tick;
        }
    }

    void Respawn(ArenaHero h)
    {
        // Super charge is kept across respawns, like the native game.
        h.X = h.TargetX = h.SpawnX; h.Y = h.TargetY = h.SpawnY;
        h.Hp = h.MaxHp; h.Ammo = Math.Max(1, h.Weapon.Number("MaxCharge", 3));
        h.Moving = h.MovementBlocked = h.Charging = false;
        h.Cooldown = h.ReloadTick = h.AttackUntil = Tick;
        h.ReloadRemainder = 0; h.LastAttack = h.LastDamage = h.LastHeal = -1;
        h.AttackAge = 63; h.KilledAt = -1;
        h.Effects.Clear(); h.StunnedUntil = h.HealingSuppression = h.HealingSuppressedUntil = 0;
        h.ProtectedUntil = Tick + SpawnProtectionTicks;
        volleys.RemoveAll(v => v.Owner == h);
    }
}
