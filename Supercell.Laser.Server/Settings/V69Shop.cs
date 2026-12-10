using Supercell.Laser.Logic.Home.Items;

namespace Supercell.Laser.Server.Settings;

// Offer IDs are stored on the account. Give new products new IDs.
public static class V69Shop
{
    public static void Populate(ClientHome home)
    {
        int colt = Csv.table(Csv.Class.character).find("Gunslinger");
        int bandita = Csv.table(Csv.Class.skin).find("BanditGirlBandita");
        if (Csv.brawler(colt) == null || bandita < 0 || Csv.skins()[bandita].disabled)
            throw new InvalidDataException("Missing V69 shop brawler or skin");

        home.OfferBundles.AddRange(new[]
        {
            Offer(3, "Монеты и очки силы", 49,
                new(ShopItem.Coins, 1000), new(ShopItem.PowerPoints, 500)),
            Offer(4, "Кольт", 79, new LogicGemOffer(ShopItem.Brawler, 1, colt)),
            Offer(5, "Бандитка Шелли", 29, new LogicGemOffer(ShopItem.Skin, 1, bandita)),
            Offer(6, "Мегаящик", 49, new LogicGemOffer(ShopItem.MegaBox, 1))
        });
    }

    static OfferBundle Offer(int id, string title, int cost, params LogicGemOffer[] items) =>
        new() { OfferId = id, Title = title, Cost = cost, Items = items };
}
