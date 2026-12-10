namespace Supercell.Laser.Logic.Battle;
public static partial class BattleSimulation
{
    // v64 BattlePlayer.Encode: an unset skin must resolve to the character's
    // DefaultSkin, rather than a null reference or another character's skin.
    public static int battleSkin(int character, int selected)
    {
        var skins = Csv.skins();
        var chars = Csv.table(Csv.Class.character);
        if (chars == null || character < 0 || character >= chars.size())
            throw new InvalidDataException($"Invalid battle character: {character}");
        string name = chars.value(character, "DefaultSkin");
        if (selected >= 0 && selected < skins.Count && !skins[selected].disabled)
        {
            var confs = Csv.table("csv_logic/skin_confs.csv");
            string conf = Csv.table(Csv.Class.skin).value(selected, "Conf");
            // Leon configurations can also name his clone: Ninja;NinjaFake.
            if (confs.value(confs.find(conf), "Character").Split(';').Contains(chars.name(character)))
                return selected;
        }
        int standard = skins.FindIndex(s => s.name == name && !s.disabled);
        if (standard < 0)
            throw new InvalidDataException($"Missing default battle skin: {character} ({name})");
        return standard;
    }

    public static int battleStat(int value, BattleRules rules)
    {
        return value * (100 + rules.PowerLevel * rules.StatIncreasePercent) / 100;
    }

    public static Hero makeHero(int character, int skin, int x, int y, BattleRules rules)
    {
        Hero h = new()
        {
            Rules = rules
        };
        h.character = character;
        h.skin = battleSkin(character, skin);
        h.x = h.targetX = x;
        h.y = h.targetY = y;
        var rows = Csv.characters();
        if (character >= 0 && character < (int)(rows.size()))
        {
            h.hp = rows[character].hitpoints > 0 ? battleStat(rows[character].hitpoints, rules) : 1;
            h.maxHp = h.hp;
            h.speed = rows[character].speed;
            h.weapon = rows[character].weapon;
            h.ultimate = rows[character].ultimate;
            if (Csv.skill(h.weapon) is { } sk)
                h.ammo = sk.maxCharge * 1000;
        }

        return h;
    }

    public static bool spawn(MapData map, char digit, out int x, out int y)
    {
        x = y = 0;
        for (int row = 0; row < map.height; ++row)
        {
            var col = map.rows[row].IndexOf(digit);
            if (col == -1)
                continue;
            x = (int)(col) * tile + tile / 2;
            y = row * tile + tile / 2;
            return true;
        }

        return false;
    }

    public static Vec<int> defaultPins(int character)
    {
        Vec<int> pins = new();
        var t = Csv.table("csv_logic/emotes.csv");
        if (t == null)
            return pins;
        var chars = Csv.characters();
        string name = character >= 0 && character < (int)(chars.size()) ? chars[character].name : "";
        for (int i = 0; i < t.size() && !name.empty(); ++i)
        {
            if (t.value(i, "Character") == name && t.value(i, "Skin").empty() && !t.flag(i, "Disabled"))
            {
                pins.push_back(i);
                break;
            }
        }

        foreach (var common in new[]
        {
            "emoji_rage",
            "emoji_sad",
            "emoji_smile",
            "emoji_happy"
        }

        )
        {
            int id = t.find(common);
            if (id >= 0)
                pins.push_back(id);
        }

        return pins;
    }
}
