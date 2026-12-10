using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Logic.Home.Items;
public sealed record LogicGemOffer(ShopItem Type, int Count, int ItemId = -1)
{
    public int DropType => Type switch
    {
        ShopItem.Coins => GatchaDrop.Coins,
        ShopItem.Gems => GatchaDrop.Gems,
        ShopItem.PowerPoints => GatchaDrop.PowerPoints,
        ShopItem.Bling => GatchaDrop.Blings,
        _ => 0
    };

    public void Encode(Writer writer)
    {
        writer.vint((int)Type);
        writer.vint(Count);
        if (Type == ShopItem.Brawler)
            writer.dataRef(Csv.Class.character, ItemId);
        else
            writer.dataRef(0, 0);
        writer.vint(Type == ShopItem.Skin ? Csv.Class.skin * 1000000 + ItemId : 0);
    }
}
