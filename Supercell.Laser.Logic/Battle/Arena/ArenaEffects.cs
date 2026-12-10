namespace Supercell.Laser.Logic.Battle.Arena;

// BublBrawl Poison/Buff and Character.ApplyPoison adapted to the V70
// status_effects_logic table. No dependency on Server or BublCore assemblies.
// Source license: ThirdParty/BublBrawl/COPYING.
public sealed class ArenaStatusEffect
{
    public ArenaRow Data;
    public ArenaHero Source;
    public int Applied, Expires, NextTrigger;
}

public sealed partial class ArenaBattle
{
    public bool ApplyStatus(ArenaHero target, ArenaHero source, string name)
    {
        if (target.Hp <= 0 || !target.Connected || string.IsNullOrEmpty(name)) return false;
        // Projectiles reference the skin table in some V70 releases.
        var data = ArenaData.Named("status_effects_logic", name);
        if (data == null)
        {
            var skin = ArenaData.Named("status_effects_skin", name);
            if (skin != null) data = ArenaData.Named("status_effects_logic", skin.Value["Logic"]);
        }
        if (data == null) return false;
        var row = data.Value;
        if ((row.Flag("FullStun") || row.Number("SpeedReducePercent") > 0 || row.Number("SpeedReduceAbsolute") > 0) &&
            HasStatus(target, "CcImmunity")) return false;
        int duration = row.Number("DurationTicks");
        if (duration <= 0) return false;
        if (row.Flag("FullStun") || row.Flag("Stasis")) volleys.RemoveAll(v => v.Owner == target);
        var old = target.Effects.FirstOrDefault(e => e.Source == source && e.Data.Id == row.Id);
        if (old != null && !row.Flag("Stacking"))
        {
            if (row.Flag("Refreshable"))
            {
                old.Applied = Tick;
                old.Expires = Tick + duration;
                old.NextTrigger = Tick + Math.Max(1, row.Number("TriggerRate", TickRate));
                return true;
            }
            return false;
        }
        if (target.Effects.Count >= 64) return false;
        target.Effects.Add(new() { Data = row, Source = source, Applied = Tick,
            Expires = Tick + duration, NextTrigger = Tick + (row.Flag("TriggerOnFirstTick") ? 0 :
                Math.Max(1, row.Number("TriggerRate", TickRate))) });
        return true;
    }

    bool Active(ArenaStatusEffect effect) => effect.Expires >= Tick &&
        (!effect.Data.Flag("CancelOnSourceDeath") || effect.Source.Hp > 0 && effect.Source.Connected);

    bool HasStatus(ArenaHero h, string flag) => h.Effects.Any(e => Active(e) && e.Data.Flag(flag));

    void TickEffects(ArenaHero h)
    {
        foreach (var effect in h.Effects.ToArray())
        {
            if (!h.Effects.Contains(effect)) continue;
            if (!Active(effect)) { h.Effects.Remove(effect); continue; }
            if (Tick < effect.NextTrigger) continue;
            effect.NextTrigger = Tick + Math.Max(1, effect.Data.Number("TriggerRate", TickRate));
            int amount = effect.Data.Number("Damage") + (int)((long)h.MaxHp * effect.Data.Number("DamageMaxHealthPercent") / 100);
            if (amount > 0)
            {
                int before = h.Hp;
                Damage(h, amount, effect.Source, chargesUlti: false);
                if (effect.Data.Flag("DamageHealSource")) Heal(effect.Source, before - h.Hp);
            }
            if (h.Hp <= 0) break;
            Heal(h, effect.Data.Number("Healing"));
            // Include a final tick at DurationTicks (e.g. Crow: 20, 40, 60).
            if (Tick >= effect.Expires) h.Effects.Remove(effect);
        }
    }

    public int Heal(ArenaHero h, int amount)
    {
        if (h.Hp <= 0 || !h.Connected || amount <= 0) return 0;
        if (Tick < h.HealingSuppressedUntil)
            amount = (int)((long)amount * (100 - h.HealingSuppression) / 100);
        int healed = Math.Min(amount, h.MaxHp - h.Hp);
        h.Hp += healed;
        return healed;
    }

    int MovementSpeed(ArenaHero h)
    {
        int speed = Math.Max(0, h.Character.Number("Speed", 770));
        if (Tick < h.StunnedUntil || HasStatus(h, "FullStun") || HasStatus(h, "Stasis")) return 0;
        int reduction = 0, absolute = 0, boost = 0, boostAbsolute = 0;
        foreach (var e in h.Effects.Where(Active))
        {
            reduction = Math.Max(reduction, e.Data.Number("SpeedReducePercent"));
            absolute = Math.Max(absolute, e.Data.Number("SpeedReduceAbsolute"));
            boost = Math.Max(boost, e.Data.Number("SpeedBoostPercent"));
            boostAbsolute = Math.Max(boostAbsolute, e.Data.Number("SpeedBoostAbsolute"));
        }
        return Math.Max(0, speed * Math.Max(0, 100 + boost - reduction) / 100 + boostAbsolute - absolute);
    }

    static int ProjectileDamage(ArenaProjectile p, double travelled)
    {
        int start = p.Data.Number("DamagePercentStart", 100), end = p.Data.Number("DamagePercentEnd", 100);
        int from = Math.Clamp(p.Data.Number("DamageChangeStartPromille"), 0, 1000);
        int to = Math.Clamp(p.Data.Number("DamageChangeEndPromille", 1000), from, 1000);
        double progress = 1000 * (1 - Math.Max(0, p.Remaining - travelled) / Math.Max(1, p.TravelRange));
        double fraction = to == from ? (progress >= to ? 1 : 0) : Math.Clamp((progress - from) / (to - from), 0, 1);
        return Math.Max(0, (int)(p.Damage * (start + (end - start) * fraction) / 100));
    }

    void ProjectileHit(ArenaProjectile projectile, ArenaHero target, double travelled, int? damage = null)
    {
        int amount = damage ?? ProjectileDamage(projectile, travelled);
        int before = target.Hp;
        Damage(target, amount, projectile.Owner, projectile.Ulti);
        if (target.Hp == before) return;
        Heal(projectile.Owner, (int)((long)(before - target.Hp) * projectile.Data.Number("LifeStealPercent") / 100));
        if (target.Hp <= 0) return;
        ApplyStatus(target, projectile.Owner, projectile.Data["StatusEffectEnemy"]);
        ApplyStatus(projectile.Owner, projectile.Owner, projectile.Data["StatusEffectSelfOnHit"]);
        int stun = projectile.Data.Number("StunLengthMS");
        if (stun > 0 && !HasStatus(target, "CcImmunity"))
        {
            target.StunnedUntil = Math.Max(target.StunnedUntil, Tick + Ticks(stun));
            volleys.RemoveAll(v => v.Owner == target);
        }
        int suppression = Math.Clamp(projectile.Data.Number("SuppressHealing"), 0, 100);
        int duration = projectile.Data.Number("SuppressHealingTicks");
        if (suppression > 0 && duration > 0)
        {
            if (Tick >= target.HealingSuppressedUntil) target.HealingSuppression = 0;
            target.HealingSuppression = Math.Max(target.HealingSuppression, suppression);
            target.HealingSuppressedUntil = Math.Max(target.HealingSuppressedUntil, Tick + duration);
        }
    }
}
