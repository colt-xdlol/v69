using System.Text.Json;
using Supercell.Laser.Logic.Battle.Objects;

namespace Supercell.Laser.Logic.Battle.Arena;

// Layouts were extracted from the ARM64 decoder of BSP-v69.apk (69.229.1).
public static class V69BattleEncoding
{
    static readonly JsonDocument world = Load("v69_battle_schema.json");
    static readonly JsonDocument characters = Load("v69_character_schema.json");
    static JsonDocument Load(string name) => JsonDocument.Parse(typeof(V69BattleEncoding).Assembly
        .GetManifestResourceStream("Supercell.Laser.Logic.Battle.Arena." + name)!);
    public static bool SupportsCharacter(int id) => characters.RootElement.GetProperty("characters").TryGetProperty(id.ToString(), out _);

    static void Field(BitWriter b, JsonElement row, int? value = null)
    {
        int v = value ?? row.GetProperty("value").GetInt32(), n = row.GetProperty("width").GetInt32();
        switch (row.GetProperty("kind").GetString())
        {
            case "flag": b.boolean(v != 0); break;
            case "positive": b.positiveInt(v, n); break;
            case "signed": b.intValue(v, n); break;
            case "variable": b.positiveVInt(v, n); break;
            case "zero": b.oftenZero(v, n); break;
            default: throw new InvalidDataException("Unknown V69 field codec");
        }
    }

    public static void Character(BitWriter b, ArenaHero h, bool own, int tick)
    {
        var root = characters.RootElement;
        string branch = (own ? "own" : "other") + (h.Hp <= 0 ? "die" : "");
        string plan = root.GetProperty("characters").GetProperty(h.Character.Id.ToString()).GetProperty(branch).GetString();
        int slot = -1;
        foreach (var row in root.GetProperty("plans").GetProperty(plan).EnumerateArray())
        {
            string tag = row.GetProperty("field").GetString();
            if (tag == "0xf9") slot++;
            if (tag == "0x114")
            {
                bool custom = h.Skin != ArenaData.Named("skins", h.Character["DefaultSkin"])?.Id;
                b.boolean(custom);
                if (custom) b.positiveVInt(h.Skin, 4);
                continue;
            }
            int? v = row.GetProperty("semantic").GetString() switch
            {
                "x" => h.X, "y" => h.Y, "owner" => h.Team << 4 | h.Index,
                "hp" => h.Hp, "max_hp" => h.MaxHp, "angle" => h.Angle,
                "facing_angle" => h.FacingAngle, "ammo" => h.AmmoCharge,
                "weapon_id" => h.Weapon.Id, "ultimate_id" => h.Ultimate?.Id ?? 0,
                _ => null
            };
            if (tag == "0x5a") v = h.Charging || h.Moving && !h.MovementBlocked ? 1 : h.LastAttack >= 0 && h.AttackAge < 3 ? 2 : 0;
            if (tag == "0x5c" && h.LastAttack >= 0) v = Math.Clamp(h.AttackAge, 0, 63);
            if (tag == "0x1e9" && slot == 0) v = Math.Max(0, h.Cooldown - tick);
            Field(b, row, v);
        }
    }

    public static void Projectile(BitWriter b, ArenaProjectile p)
    {
        var data = Csv.projectile(p.Data.Id);
        foreach (var row in world.RootElement.GetProperty("projectile").EnumerateArray())
        {
            string tag = row.GetProperty("field").GetString(), semantic = row.GetProperty("semantic").GetString();
            if (semantic is "x" or "y" && data?.fixedXY == true)
            {
                b.intValue(semantic == "x" ? p.X : p.Y, 16);
                continue;
            }
            if (semantic == "angle" && data?.hidden == true) continue;
            int? value = semantic switch
            {
                "x" => p.X, "y" => p.Y, "owner" => p.Owner.Team << 4 | p.Owner.Index,
                "state" => p.State, "progress" => p.Total, "angle" => p.Angle, _ => null
            };
            Field(b, row, value);
        }
    }

    static void Part(BitWriter b, JsonElement rows, Func<string, int?> value)
    {
        foreach (var row in rows.EnumerateArray()) Field(b, row, value(row.GetProperty("field").GetString()));
    }

    static BitWriter World(int variation, int width, int height, int tileFlags, IReadOnlyList<ArenaHero> heroes,
        ArenaHero own, IReadOnlyList<ArenaProjectile> projectiles, int tick, bool skipTiles,
        int[] roster = null, Duel duel = null)
    {
        var schema = world.RootElement.GetProperty(variation.ToString());
        BitWriter b = new();
        int round = 0;
        Part(b, schema.GetProperty("prefix"), tag => tag switch
        {
            "0x11c" => 1000000 + own.Index,
            "0x128" when duel != null => duel.resetAt >= 0 || duel.winner >= 0 ? 1 : 0,
            "0x12a" when duel != null => Math.Min(duel.round, 7),
            "0x12c" when duel != null => round < duel.roundWinners.Count ? duel.roundWinners[round++] : NextRound(),
            "0x12e" when duel != null => duel.winner,
            _ => null
        });
        int NextRound() { round++; return -1; }
        int xBits = width < 22 ? 5 : 6;
        b.positiveInt(skipTiles ? 1 : 0, xBits); b.positiveInt(0, 6);
        b.positiveInt(skipTiles ? 0 : width - 1, xBits); b.positiveInt(skipTiles ? 0 : height - 1, 6);
        if (!skipTiles) for (int i = 0; i < tileFlags; i++) b.boolean(false);
        Part(b, schema.GetProperty("map_tail"), _ => null);
        foreach (var h in heroes)
        {
            if (h == own) Part(b, schema.GetProperty("own_player"), tag => tag == "0x139" ? Math.Clamp(h.UltiCharge, 0, 4000) : null);
            Part(b, schema.GetProperty("player"), tag => tag switch
            {
                "0x144" => roster?[h.Index] ?? 0,
                "0x148" => h.Hp > 0 ? 1 : 0,
                "0x149" => h.Hp > 0 && h.UltiReady ? 1 : 0,
                _ => null
            });
        }
        Part(b, schema.GetProperty("post_players"), tag => tag == "0x170" ? heroes.Count(h => h.Hp > 0) : null);
        foreach (var h in heroes)
        {
            bool score = variation == 3 && h.Stars > 0;
            b.boolean(score);
            if (score) b.positiveVInt(Math.Min(h.Stars, 255), 3);
            b.boolean(false);
        }
        b.positiveVInt(heroes.Count + projectiles.Count, 4);
        foreach (var h in heroes) { b.intValue(0, 2); b.positiveVInt(h.Character.Id, 4); }
        foreach (var p in projectiles) { b.intValue(1, 2); b.positiveVInt(p.Data.Id, 4); }
        foreach (var h in heroes) b.positiveVInt(h.Index, 5);
        foreach (var p in projectiles) b.positiveVInt(p.Index, 5);
        b.boolean(false);
        foreach (var h in heroes) Character(b, h, h == own, tick);
        foreach (var p in projectiles) Projectile(b, p);
        b.boolean(false);
        return b;
    }

    public static byte[] Frame(ArenaBattle battle, ArenaHero own) => World(battle.Variation, battle.Width, battle.Height,
        battle.TileFlagCount, battle.Heroes, own, battle.Projectiles, battle.Tick, false).finish(false);

    public static BitWriter DuelFrame(Duel d)
    {
        var heroes = d.heroes.Select((h, i) => {
            var a = ArenaHero.Create(i, i, i == 0 ? (long)d.player : -1, i == 0 ? "Player" : "Bot", i == 0, h.character, h.skin);
            a.X = h.x; a.Y = h.y; a.Hp = h.hp; a.MaxHp = h.maxHp; a.Angle = h.angle;
            a.AttackAngle = h.attackAngle; a.LastAttack = h.attackSequence == 0 ? -1 : d.tick - h.attackTick;
            a.AttackAge = h.attackTick; a.Moving = h.moving; a.AmmoCharge = h.ammo;
            a.Cooldown = d.tick + Math.Max(0, h.cooldown); a.UltiCharge = h.superCharge;
            return a;
        }).ToArray();
        var shots = d.shots.Where(p => p.due <= d.tick).Select(p => new ArenaProjectile {
            Index = p.id, Data = ArenaData.At("projectiles_logic", p.data), Owner = heroes[p.owner],
            X = p.x, Y = p.y, Angle = p.angle, State = p.state, Total = p.progress }).ToArray();
        return World(d.variation, d.width, d.height, 0, heroes, heroes[0], shots, d.tick, true, d.currentHero, d);
    }
}
