namespace Supercell.Laser.Logic.Battle.Arena;

// Super (ultimate) skills: input kind 1. Attack supers reuse the weapon volley
// pipeline, Charge supers move the hero (dash or jump), StatusEffect supers
// apply ActivationSelfStatusEffects. Other behaviours keep their charge.
public sealed partial class ArenaBattle
{
    // Charge types that fly over walls and resolve their damage on landing.
    static bool JumpCharge(string type) => type.Contains("Jump") || type.Contains("Leap") ||
        type is "Underground" or "Ghost" or "Cannon" or "Dodge";

    public bool Super(ArenaHero h, ArenaInput input)
    {
        if (h.Ultimate is not { } ult || !h.UltiReady || h.Hp <= 0 || h.Charging || Disabled(h)) return false;
        if (Tick < h.AttackUntil) return false;
        bool used = ult["BehaviorType"] switch
        {
            "Attack" => Fire(h, ult, input, true),
            "Charge" => StartCharge(h, ult, input, true),
            "StatusEffect" => SelfStatus(h, ult),
            _ => false,
        };
        if (!used) return false;
        h.UltiCharge = 0;
        h.ProtectedUntil = 0;
        // Do not let the weapon interrupt the super animation and volleys.
        h.Cooldown = Math.Max(h.Cooldown, h.AttackUntil);
        h.ReloadTick = Math.Max(h.ReloadTick, h.Cooldown);
        return true;
    }

    bool SelfStatus(ArenaHero h, ArenaRow ult)
    {
        var names = ult["ActivationSelfStatusEffects"].Split(';', StringSplitOptions.RemoveEmptyEntries);
        if (names.Length == 0) return false;
        bool applied = false;
        foreach (var name in names) applied |= ApplyStatus(h, h, name);
        if (!applied) return false;
        h.LastAttack = Tick; h.AttackAge = 0;
        h.AttackUntil = Tick + Ticks(Math.Max(50, ult.Number("ActiveTime")));
        return true;
    }

    bool StartCharge(ArenaHero h, ArenaRow ult, ArenaInput input, bool ulti = false)
    {
        if (Aim(h, input) is not { } vector) return false;
        var (dx, dy) = vector;
        int speed = ult.Number("ChargeSpeed");
        if (speed <= 0) return false;
        int range = SkillRange(ult);
        bool jump = JumpCharge(ult["ChargeType"]);
        double length = Math.Sqrt(DistanceSquared(dx, dy));
        // Auto-aim can select an enemy standing at exactly our position.
        // Without a direction the charge would produce NaN coordinates.
        if (length == 0) return false;
        // Jumps land on the aimed point; dashes always use the full charge range.
        double distance = jump ? Math.Clamp(length, Math.Min(300, range), range) : range;
        double perTick = speed / (double)TickRate;
        h.Charging = true; h.ChargeJump = jump; h.ChargeUlti = ulti;
        h.ChargeX = h.X; h.ChargeY = h.Y;
        h.ChargeOpenX = h.X; h.ChargeOpenY = h.Y;
        h.ChargeDx = dx / length * perTick; h.ChargeDy = dy / length * perTick;
        h.ChargeRemaining = distance;
        h.ChargeDamage = Math.Max(0, ult.Number("Damage"));
        h.ChargeHits.Clear();
        h.Moving = false;
        h.Angle = h.AttackAngle = Angle(dy, dx);
        h.LastAttack = Tick; h.AttackAge = 0;
        h.AttackUntil = Tick + (int)Math.Ceiling(distance / perTick) + 1;
        return true;
    }

    void ChargeStep(ArenaHero h)
    {
        h.MovementBlocked = false;
        if (Disabled(h)) { EndCharge(h); return; }
        double speed = Math.Sqrt(h.ChargeDx * h.ChargeDx + h.ChargeDy * h.ChargeDy);
        double length = Math.Min(h.ChargeRemaining, speed);
        int steps = Math.Max(1, (int)Math.Ceiling(length / 25));
        int radius = h.CollisionRadius;
        bool stopped = false;
        for (int i = 0; i < steps; i++)
        {
            double nx = h.ChargeX + h.ChargeDx / speed * length / steps;
            double ny = h.ChargeY + h.ChargeDy / speed * length / steps;
            if (nx < radius || ny < radius || nx > Width * 300 - radius || ny > Height * 300 - radius) { stopped = true; break; }
            bool open = CanOccupy(nx, ny, radius);
            if (!open && !h.ChargeJump) { stopped = true; break; }
            h.ChargeX = nx; h.ChargeY = ny;
            if (open) { h.ChargeOpenX = (int)Math.Round(nx); h.ChargeOpenY = (int)Math.Round(ny); }
            if (!h.ChargeJump && h.ChargeDamage > 0)
                foreach (var e in Heroes.Where(e => e.Team != h.Team && e.Hp > 0 && e.Connected && !h.ChargeHits.Contains(e.Index)).ToArray())
                {
                    long reach = radius + e.CollisionRadius;
                    double ex = e.X - nx, ey = e.Y - ny;
                    if (ex * ex + ey * ey > reach * reach) continue;
                    h.ChargeHits.Add(e.Index);
                    Damage(e, h.ChargeDamage, h, ulti: h.ChargeUlti);
                }
        }
        h.ChargeRemaining -= length;
        h.X = (int)Math.Round(h.ChargeX); h.Y = (int)Math.Round(h.ChargeY);
        if (stopped) h.MovementBlocked = true;
        if (stopped || h.ChargeRemaining <= .000001) EndCharge(h, land: true);
    }

    void EndCharge(ArenaHero h, bool land = false)
    {
        if (!h.Charging) return;
        h.Charging = false;
        if (!CanOccupy(h.X, h.Y, h.CollisionRadius)) { h.X = h.ChargeOpenX; h.Y = h.ChargeOpenY; }
        h.TargetX = h.X; h.TargetY = h.Y; h.Moving = false;
        h.AttackUntil = Math.Min(h.AttackUntil, Tick + 1);
        if (!land || !h.ChargeJump || h.ChargeDamage <= 0) return;
        const int landingRadius = 450;
        foreach (var e in Heroes.Where(e => e.Team != h.Team && e.Hp > 0 && e.Connected).ToArray())
        {
            long reach = landingRadius + e.CollisionRadius;
            if (DistanceSquared(e.X - h.X, e.Y - h.Y) <= reach * reach) Damage(e, h.ChargeDamage, h, ulti: h.ChargeUlti);
        }
    }
}
