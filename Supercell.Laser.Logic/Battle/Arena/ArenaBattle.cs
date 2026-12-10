namespace Supercell.Laser.Logic.Battle.Arena;

// V70 arena state. Core combat rules are adapted from BublBrawl; wire layouts
// and the match lifecycle remain native to this server.
public sealed class ArenaHero
{
    public int Index, Team;
    public long Account;
    public string Name = "";
    public ArenaRow Character, Weapon;
    public ArenaRow? Ultimate;
    public int Skin;
    public bool Human, Connected = true, Ready;
    public int X = 1500, Y = 1500, TargetX = 1500, TargetY = 1500, SpawnX, SpawnY;
    public bool Moving;
    public int Angle, MoveAngle, AttackAngle, Hp = 3900, MaxHp = 3900, LastInput = -1, Cooldown, ReloadTick;
    public int AmmoCharge = 3000;
    public int Ammo { get => AmmoCharge / 1000; set => AmmoCharge = Math.Max(0, value) * 1000; }
    public int ReloadRemainder, LastAttack = -1, AttackUntil, AttackAge, LastHeal = -1;
    public bool MovementBlocked;
    public readonly List<ArenaStatusEffect> Effects = new();
    public int StunnedUntil, HealingSuppression, HealingSuppressedUntil;
    public int CollisionRadius => Math.Clamp(Character.Number("CollisionRadius", 120), 1, 300);
    public int FacingAngle => LastAttack < 0 ? Angle : AttackAngle;
    public int KilledAt = -1, LastDamage = -1, Damage, Kills, Deaths, Rank;
    // Super: 4000 is a full charge (V70 own-player field 0x141).
    public int UltiCharge;
    public bool UltiReady => UltiCharge >= ArenaBattle.FullUltiCharge;
    // Bounty stars carried by this hero, and post-respawn protection.
    public int Bounty = ArenaBattle.BaseBounty, ProtectedUntil;
    // Bounty stars this hero collected; the corner score is their team sum (V70 player field 0x193).
    public int Stars;
    // Battle pin (V70 player field 0x160): index into the loading emotes.
    public int Pin = -1, PinTick;
    // Charge/jump super in progress.
    public bool Charging, ChargeJump, ChargeUlti;
    public double ChargeX, ChargeY, ChargeDx, ChargeDy, ChargeRemaining;
    public int ChargeDamage, ChargeOpenX, ChargeOpenY;
    public readonly HashSet<int> ChargeHits = new();

    public static ArenaHero Create(int index, int team, long account, string name, bool human = false,
        int characterId = 0, int selectedSkin = -1)
    {
        var character = ArenaData.At("characters", characterId);
        if (character.Flag("Disabled") || character["Type"] != "Hero" || Csv.brawler(characterId) == null)
            throw new InvalidDataException("Invalid selected battle character: " + characterId);
        if (!ArenaEncoding.SupportsCharacter(characterId))
            throw new InvalidDataException("Missing V70 character layout: " + characterId);
        var weapon = ArenaData.Named("skills", character["WeaponSkill"])
            ?? throw new InvalidDataException("Missing character weapon: " + character.Name);
        int skin = BattleSimulation.battleSkin(characterId, selectedSkin);
        return new() { Index = index, Team = team, Account = account, Name = name,
            Human = human, Character = character, Weapon = weapon, Skin = skin,
            Ultimate = ArenaData.Named("skills", character["UltimateSkill"]) };
    }
}

public sealed class ArenaProjectile
{
    public int Index, X, Y, Damage, Angle, State, Total, Ended = -1;
    public ArenaHero Owner;
    public ArenaRow Data;
    public double Dx, Dy, Remaining, TravelRange = 2300;
    public double PreciseX = double.NaN, PreciseY = double.NaN;
    public HashSet<int> Hits = new();
    public readonly Dictionary<int, int> NextHit = new();
    public bool Ulti;
    // Area effect spawned where the projectile hits or lands.
    public ArenaRow? Area;
}

public sealed partial class ArenaBattle
{
    public const int TickRate = 20;
    public readonly int Location, Variation, Width, Height, TileFlagCount, Duration, LoadingTicks;
    public readonly ArenaRow Mode;
    public readonly MapData Map;
    public readonly List<ArenaHero> Heroes;
    public List<ArenaProjectile> Projectiles = new();
    public readonly int[] Scores;
    readonly List<(ArenaHero Hero, ArenaInput Input)> inputs = new();
    public int Tick, WaitTicks, NextObject;
    public int? Winner;
    public bool Started, Finished;
    public int VisionTick => Tick + WaitTicks;

    // Length of a mode with a visible countdown (game_mode_variations BattleTicks,
    // in seconds: Bounty 120), or null when the server setting applies.
    public static int? ClockSeconds(int location)
    {
        var mode = ArenaData.Mode(location);
        int seconds = mode.Number("BattleTicks");
        return mode.Flag("HasDownwardsTickingClock") && seconds > 0 ? seconds : null;
    }

    public ArenaBattle(int location, List<ArenaHero> heroes, int durationSeconds = 150, int loadingSeconds = 20)
    {
        Location = location;
        Mode = ArenaData.Mode(location);
        Variation = Mode.Number("Variation");
        ArenaData.Capacity(location);
        Map = Csv.map(ArenaData.At("locations", location)["Map"]) ?? throw new InvalidDataException("Missing arena map");
        Width = Map.width; Height = Map.height;
        if (Width < 1 || Width > 64 || Height < 1 || Height > 64 || Map.rows.Any(r => r.Length != Width))
            throw new InvalidDataException("Invalid arena map dimensions");
        if (heroes.Count < 2 || heroes.Count > 10 || heroes.Select(h => h.Index).Distinct().Count() != heroes.Count ||
            heroes.Any(h => h.Index < 0 || h.Index >= heroes.Count || h.Team < 0 || h.Team >= Mode.Number("TeamCount")))
            throw new InvalidDataException("Invalid arena roster");
        Heroes = heroes; Duration = durationSeconds * TickRate; LoadingTicks = loadingSeconds * TickRate;
        Scores = new int[Math.Max(1, Mode.Number("TeamCount"))]; NextObject = heroes.Count;
        foreach (var row in Map.rows)
            foreach (char code in row)
            {
                var tile = ArenaData.Tile(code);
                bool movement = tile.Flag("BlocksMovement"), projectiles = tile.Flag("BlocksProjectiles");
                bool destruction = tile.Flag("IsDestructible") || tile.Flag("IsDestructibleNormalWeapon") && (movement || projectiles);
                bool wall = movement && projectiles && !tile.Flag("IsDestructible");
                TileFlagCount += (destruction || tile.Flag("RestoreAfterDynamicOverlap") || wall ? 1 : 0) + (projectiles ? 1 : 0);
            }
        SpawnHeroes();
    }

    void SpawnHeroes()
    {
        List<(int X, int Y)> all = new();
        var teams = new[] { new List<(int X, int Y)>(), new List<(int X, int Y)>() };
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (Map.rows[y][x] is '1' or '2')
                {
                    var point = (x * 300 + 150, y * 300 + 150);
                    all.Add(point); teams[Map.rows[y][x] - '1'].Add(point);
                }
        if (all.Count == 0) all.Add(NearestOpen(Width * 150, Height * 150));
        Dictionary<int, int> counters = new();
        foreach (var h in Heroes)
        {
            var pool = Variation == 6 ? all : teams[h.Team].Count > 0 ? teams[h.Team] : all;
            int index = Variation == 6 ? h.Index : counters.GetValueOrDefault(h.Team);
            (h.X, h.Y) = pool[index % pool.Count];
            h.SpawnX = h.TargetX = h.X; h.SpawnY = h.TargetY = h.Y;
            h.Hp = h.MaxHp = h.Character.Number("Hitpoints", 3700);
            h.Ammo = h.Weapon.Number("MaxCharge", 3);
            counters[h.Team] = counters.GetValueOrDefault(h.Team) + 1;
        }
    }

    public bool Open(int x, int y, bool projectile = false) => x >= 0 && y >= 0 && x < Width * 300 && y < Height * 300 &&
        !ArenaData.Tile(Map.rows[y / 300][x / 300]).Flag(projectile ? "BlocksProjectiles" : "BlocksMovement");
    (int X, int Y) NearestOpen(int x, int y)
    {
        var points = from yy in Enumerable.Range(0, Height) from xx in Enumerable.Range(0, Width)
                     let p = (X: xx * 300 + 150, Y: yy * 300 + 150) where Open(p.X, p.Y) select p;
        return points.OrderBy(p => DistanceSquared(p.X - x, p.Y - y)).First();
    }
    static long DistanceSquared(int x, int y) => (long)x * x + (long)y * y;
    static int Angle(double y, double x) => ((int)(Math.Atan2(y, x) * 180 / Math.PI) % 360 + 360) % 360;
    static int Ticks(int ms) => Math.Max(1, (ms + 49) / 50);

    public void AddInputs(ArenaHero hero, IReadOnlyList<ArenaInput> received)
    {
        if (Finished || !Heroes.Contains(hero) || !hero.Connected) return;
        hero.Ready = true;
        if (inputs.Count + received.Count <= 512) inputs.AddRange(received.Select(i => (hero, i)));
    }
    static bool Acknowledge(ArenaHero h, ArenaInput i)
    {
        if (h.LastInput >= 0)
        {
            int delta = (i.Index - h.LastInput) & 0x7fff;
            if (delta == 0 || delta > 0x3fff) return false;
        }
        h.LastInput = i.Index; return true;
    }
    public const int FullUltiCharge = 4000, BaseBounty = 2, MaxBounty = 7, PinTicks = 40, PinCount = 5;
    public const int RespawnTicks = 60, SpawnProtectionTicks = 60;

    void Input(ArenaHero h, ArenaInput i)
    {
        if (!Acknowledge(h, i)) return;
        // Pins remain available to eliminated heroes, like the native client allows.
        if (i.Kind == 9)
        {
            if (i.Emote is >= 0 and < PinCount) { h.Pin = i.Emote; h.PinTick = VisionTick; }
            return;
        }
        if (h.Hp <= 0) return;
        if (i.Kind == 2)
        {
            if (h.Charging) return;
            h.TargetX = Math.Clamp(i.X, 150, Width * 300 - 150);
            h.TargetY = Math.Clamp(i.Y, 150, Height * 300 - 150); h.Moving = true;
        }
        else if (i.Kind == 0) Attack(h, i);
        else if (i.Kind == 1) Super(h, i);
    }

    // Percent damage reduction granted by active status effects (e.g. Rock super).
    int DamageReduction(ArenaHero h)
    {
        int reduction = 0;
        foreach (var e in h.Effects)
            if (Active(e)) reduction = Math.Max(reduction, Math.Max(e.Data.Number("ShieldPercent"), e.Data.Number("DamageReducePercent")));
        return Math.Clamp(reduction, 0, 100);
    }

    // Returns the hit points actually removed. Damage from an enemy charges the
    // source's super (V70 UltiChargeMul / UltiChargeUltiMul, percent of damage).
    public int Damage(ArenaHero victim, int amount, ArenaHero source = null, bool ulti = false, bool chargesUlti = true)
    {
        if (victim.Hp <= 0 || amount <= 0) return 0;
        if (HasStatus(victim, "AttackImmunity") || HasStatus(victim, "Stasis")) return 0;
        bool enemy = source != null && source != victim && source.Team != victim.Team;
        if (enemy && Tick < victim.ProtectedUntil) return 0;
        if (enemy)
        {
            // DamageBoostPercent of the attacker's active statuses (e.g. Rock's weapon buff).
            int boost = source.Effects.Where(Active).Select(e => e.Data.Number("DamageBoostPercent")).DefaultIfEmpty(0).Max();
            if (boost > 0) amount = (int)Math.Min(int.MaxValue, (long)amount * (100 + boost) / 100);
        }
        int reduction = DamageReduction(victim);
        if (reduction > 0) amount = (int)((long)amount * (100 - reduction) / 100);
        if (amount == 0) return 0;
        amount = Math.Min(victim.Hp, Math.Max(0, amount)); victim.Hp -= amount; victim.LastDamage = Tick;
        victim.Effects.RemoveAll(e => e.Data.Flag("CancelOnDamage"));
        if (enemy)
        {
            source.Damage += amount;
            if (chargesUlti) ChargeUlti(source, amount, ulti);
        }
        if (victim.Hp != 0) return amount;
        if (Variation == 6) victim.Rank = Math.Max(2, Heroes.Count(h => h.Hp > 0) + 1);
        victim.Deaths++; victim.KilledAt = Tick; victim.Moving = false;
        victim.Effects.Clear();
        victim.Charging = false;
        volleys.RemoveAll(v => v.Owner == victim);
        if (enemy)
        {
            source.Kills++;
            if (Variation == 3)
            {
                // Bounty: the killer collects the victim's stars and raises its own bounty.
                Scores[source.Team] += victim.Bounty;
                source.Stars += victim.Bounty;
                source.Bounty = Math.Min(MaxBounty, source.Bounty + 1);
            }
            else Scores[source.Team]++;
        }
        victim.Bounty = BaseBounty;
        return amount;
    }

    void ChargeUlti(ArenaHero h, int damage, bool ulti)
    {
        if (h.Ultimate == null || h.Hp <= 0 || damage <= 0) return;
        int mul = h.Character.Number(ulti ? "UltiChargeUltiMul" : "UltiChargeMul", ulti ? 0 : 100);
        if (mul <= 0) return;
        h.UltiCharge = (int)Math.Min(FullUltiCharge, h.UltiCharge + (long)damage * mul / 100);
    }

    public void Disconnect(ArenaHero h)
    {
        h.Connected = false;
        // Leaving must eliminate the hero even while a temporary immunity is active.
        h.Effects.Clear();
        h.ProtectedUntil = 0;
        volleys.RemoveAll(v => v.Owner == h);
        Damage(h, h.Hp);
    }

    // Showdown gas: closes in from 30 s and reaches the centre shortly before the timer ends.
    public int GasInset()
    {
        if (Variation != 6) return 0;
        int start = Math.Min(600, Duration / 5), end = Math.Max(start + 1, Duration - 400);
        if (Tick <= start) return 0;
        int max = Math.Max(0, Math.Min(Width, Height) * 150 - 450);
        return (int)Math.Min(max, (long)max * (Tick - start) / (end - start) + 1);
    }
    public bool InGas(int x, int y, int margin = 0)
    {
        int inset = GasInset();
        if (inset <= 0) return false;
        inset += margin;
        return x < inset || y < inset || x > Width * 300 - inset || y > Height * 300 - inset;
    }

    public void Step()
    {
        if (Finished) return;
        if (!Started)
        {
            var humans = Heroes.Where(h => h.Human && h.Connected).ToArray();
            if (humans.Length == 0) { Finished = true; return; }
            if (humans.Any(h => !h.Ready))
            {
                WaitTicks++;
                foreach (var (h, i) in inputs) Acknowledge(h, i);
                inputs.Clear();
                if (WaitTicks >= LoadingTicks) Finished = true;
                return;
            }
            Started = true;
        }
        foreach (var (h, i) in inputs) Input(h, i);
        inputs.Clear();
        foreach (var h in Heroes)
        {
            if (!h.Connected) continue;
            if (h.Hp <= 0)
            {
                if (Variation == 3 && Tick - h.KilledAt >= RespawnTicks)
                    Respawn(h);
                continue;
            }
            TickEffects(h);
            if (h.Hp <= 0) continue;
            if (!h.Human) Bot(h);
            if (h.Charging) ChargeStep(h);
            else Move(h);
            TickVitals(h);
        }
        FireVolleys();
        Bullets();
        TickAreas();
        if (Variation == 6 && Tick % 20 == 0)
            foreach (var h in Heroes)
                if (h.Hp > 0 && InGas(h.X, h.Y))
                    Damage(h, Math.Max(1, h.MaxHp / 10));
        foreach (var h in Heroes)
            if (h.Pin >= 0 && ((VisionTick - h.PinTick) & 0x3fff) >= PinTicks) h.Pin = -1;
        Tick++;
        var living = Heroes.Where(h => h.Hp > 0).Select(h => h.Team).Distinct().ToArray();
        if (Variation == 6 && living.Length <= 1)
        {
            Finished = true; Winner = living.Length == 1 ? living[0] : null;
            foreach (var h in Heroes.Where(h => h.Hp > 0)) h.Rank = 1;
        }
        if (!Heroes.Any(h => h.Human && h.Connected)) Finished = true;
        // The client clock counts the wire tick (loading included), so the match
        // ends when the timer it shows reaches zero.
        if (VisionTick >= Duration)
        {
            Finished = true;
            if (Variation == 3)
            {
                int best = Scores.Max(); var leaders = Enumerable.Range(0, Scores.Length).Where(i => Scores[i] == best).ToArray();
                Winner = leaders.Length == 1 ? leaders[0] : null;
            }
            else
            {
                // If the match reaches its deadline, rank the remaining heroes
                // deterministically. Previously every tied survivor got rank 1.
                var survivors = Heroes.Where(h => h.Hp > 0).OrderByDescending(h => h.Hp)
                    .ThenByDescending(h => h.Damage).ThenBy(h => h.Index).ToArray();
                for (int i = 0; i < survivors.Length; i++) survivors[i].Rank = i + 1;
                Winner = survivors.Length > 0 ? survivors[0].Team : null;
            }
        }
    }
}
