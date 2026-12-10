namespace Supercell.Laser.Logic.Command;
public static class CommandFactory
{
    public static LogicCommand Create(int type) => type switch
    {
        515 => new BuyOfferCommand(),
        517 => new ClaimRankUpRewardCommand(),
        519 => new PurchaseOfferCommand(),
        535 => new ClaimTailRewardCommand(),
        536 => new PurchasePassProgressCommand(),
        571 => new ClaimRandomRewardCommand(),
        664 => new ClaimTrophyWorldRewardCommand(),
        505 => new SetThumbnailCommand(),
        506 => new SelectSkinCommand(),
        522 => new ViewBrawlerCommand(),
        525 => new SelectBrawlerCommand(),
        570 => new SetFavoriteCommand(),
        568 => new SetBattleCardCommand(),
        548 => new Toggle548Command(),
        567 => new Pair567Command(),
        845 => new Counter845Command(),
        _ => null
    };
}
