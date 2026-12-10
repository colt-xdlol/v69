namespace Supercell.Laser.Logic.Battle.Arena;

// Adapted from v70_fixed_v2/Tebeggdada/battle_data.py; uses the existing CSV loader.
public readonly record struct ArenaRow(CsvTable Table, int Id)
{
    public string Name => Table.name(Id);
    public string this[string column] => Table.value(Id, column);
    public int Number(string column, int fallback = 0) => int.TryParse(this[column], out int n) ? n : fallback;
    public bool Flag(string column) => Table.flag(Id, column);
}

public static class ArenaData
{
    static readonly Lazy<Dictionary<char, ArenaRow>> tiles = new(() =>
    {
        var result = new Dictionary<char, ArenaRow>();
        var table = Table("tiles");
        for (int i = 0; i < table.size(); i++)
        {
            string code = table.value(i, "TileCode");
            if (code.Length != 0) result.TryAdd(code[0], new(table, i));
        }
        return result;
    });
    public static CsvTable Table(string name) => Csv.table("csv_logic/" + name + ".csv")
        ?? throw new InvalidDataException("Missing arena table: " + name);
    public static ArenaRow At(string name, int id)
    {
        var table = Table(name);
        if (id < 0 || id >= table.size()) throw new InvalidDataException($"Unknown {name}: {id}");
        return new(table, id);
    }
    public static ArenaRow? Named(string name, string value)
    {
        var table = Table(name);
        int id = table.find(value);
        return id < 0 ? null : new ArenaRow(table, id);
    }
    public static ArenaRow Tile(char code)
    {
        return tiles.Value.TryGetValue(code, out var tile) ? tile : new(Table("tiles"), 0);
    }
    public static ArenaRow Mode(int location)
    {
        var loc = At("locations", location);
        return Named("game_mode_variations", loc["GameModeVariation"])
            ?? throw new InvalidDataException("Unknown arena mode");
    }
    public static int Capacity(int location)
    {
        var mode = Mode(location);
        if (mode.Number("Variation") is not (3 or 6)) throw new InvalidDataException("Arena supports Bounty and solo Showdown");
        int count = mode.Number("TeamCount") * mode.Number("TeamSize");
        if (count < 2 || count > 10) throw new InvalidDataException("Invalid arena capacity");
        return count;
    }
}
