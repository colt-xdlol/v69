namespace Supercell.Laser.Logic.Home.Rewards;

// One item of a delivery, ported from v64 GatchaDrop. V70 decoder 0xeebb58:
// count, data, type, skin, data, card, six VInts, then a flag (v64 had four
// VInts and no flag). Drop types are those of the V70 apply switch 0xeebc70.
public sealed class GatchaDrop(int type, int count)
{
    public const int Coins = 7, Gems = 8, PowerPoints = 24, Blings = 25;
    // V70 apply 0xeebdd4 (types 49-52, resource from 0xeed2e4): vault keys.
    public const int ResourceKey = 49, BrawlerKey = 50, SkinKey = 51, BuddyKey = 52;

    public int Type { get; } = type;
    public int Count { get; } = count;

    public void Encode(Writer w)
    {
        w.vint(Count);
        w.dataRef(0, 0); // Data (characters, emotes and so on; unused by wallet drops).
        w.vint(Type);
        w.dataRef(0, 0); // Skin.
        w.dataRef(0, 0); // Data, second reference.
        w.dataRef(0, 0); // Card.
        for (int i = 0; i < 6; i++)
            w.vint(0);
        w.boolean(false);
    }

    // Server side of the client's apply: the wallet the delivery changes.
    public void Apply(ClientAvatar avatar)
    {
        switch (Type)
        {
            case Coins: avatar.Coins = Add(avatar.Coins); break;
            case Gems: avatar.Gems = Add(avatar.Gems); break;
            case PowerPoints: avatar.PowerPoints = Add(avatar.PowerPoints); break;
            case Blings: avatar.Blings = Add(avatar.Blings); break;
            case >= ResourceKey and <= BuddyKey: avatar.VaultKeys[Type - ResourceKey] = Add(avatar.VaultKeys[Type - ResourceKey]); break;
            default: throw new InvalidOperationException("Unsupported drop type " + Type);
        }
    }

    int Add(int value) => (int)Math.Clamp((long)value + Count, 0, int.MaxValue);
}

// v64 DeliveryUnit: container type (100 is a plain reward), then its drops.
public sealed class DeliveryUnit(int type = 100)
{
    public int Type { get; } = type;
    public List<GatchaDrop> Drops { get; } = new();

    public void Encode(Writer w)
    {
        w.vint(Type);
        w.vint(Drops.Count);
        foreach (var drop in Drops)
            drop.Encode(w);
    }
}
