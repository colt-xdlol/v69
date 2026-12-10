namespace Supercell.Laser.Logic.Home.Items;
public sealed class OfferBundle
{
    public int OfferId
    {
        get; init;
    }
    public string Title { get; init; } = "";
    public int Cost
    {
        get; init;
    }
    public int MaxPurchases { get; init; } = 1;
    public DateTimeOffset? StartsAt
    {
        get; init;
    }
    public DateTimeOffset? EndsAt
    {
        get; init;
    }
    public IReadOnlyList<LogicGemOffer> Items { get; init; } = Array.Empty<LogicGemOffer>();
    public bool Purchased
    {
        get; set;
    }

    public bool IsAvailable(DateTimeOffset now) => (!StartsAt.HasValue || now >= StartsAt.Value) && (!EndsAt.HasValue || now < EndsAt.Value);
    // V70 LogicOfferBundle decoder, 0x10e59c4.
    public void Encode(Writer w)
    {
        w.vint(Items.Count);
        foreach (var item in Items)
            item.Encode(w);
        w.vint(0); // Second item list.
        w.vint(0); // Currency, 0 is gems.
        w.vint(Cost);
        for (int i = 0; i < 5; ++i)
        {
            w.vint(0);
        }

        w.boolean(false); // +0x44.
        w.vint(OfferId); // +0x48: the offer ID the client matches (0x107f26c).
        w.vint(0); // +0x4c.
        w.boolean(false);
        w.vint(0);
        w.str(Title); // 0x1096680: title, then VInt.
        w.vint(0);
        w.boolean(false); // +0x7c.
        w.str(""); // +0x60.
        w.vint(-1); // +0x78: billing package index; -1 is a gem/free offer (0x10e6660).
        w.boolean(false);
        w.vint(0);
        w.vint(0);
        w.str("");
        w.boolean(MaxPurchases == 1);
        w.boolean(Purchased);
        for (int i = 0; i < 3; ++i)
        {
            w.dataRef(0, 0);
        }

        for (int i = 0; i < 3; ++i)
        {
            w.boolean(false);
        }

        for (int i = 0; i < 3; ++i)
        {
            w.vint(0);
        }

        w.boolean(false);
        w.boolean(false);
        w.vint(0);
        w.vint(0);
        w.boolean(false);
        for (int i = 0; i < 5; ++i)
        {
            w.vint(0);
        }

        for (int i = 0; i < 3; ++i)
        {
            w.boolean(false);
        }

        w.vint(0);
        w.dataRef(0, 0);
        w.vint(0);
        w.boolean(false);
        w.boolean(false);
        w.boolean(false);
        for (int i = 0; i < 4; ++i)
        {
            w.boolean(false);
        }

        w.boolean(false);
        w.vint(0);
        w.str("");
        w.str("");
        w.str("");
        w.vint(0);
        w.vint(0);
    }
}
