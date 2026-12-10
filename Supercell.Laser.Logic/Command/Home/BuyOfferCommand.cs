namespace Supercell.Laser.Logic.Command.Home;

// 515 in V70 (execute 0xed3a5c) only records shop "new"/seen states: the first
// value selects what was seen (1: an offer, by ID at +0x24), the rest are
// arguments. It used to be treated as a purchase of offer 1, which granted
// that offer whenever the shop was opened. Purchases are command 519.
public sealed class BuyOfferCommand : LogicCommand
{
    public override int CommandType => 515;

    public override void Execute(Stream stream, HomeMode home)
    {
        stream.readVInt();
        stream.readVInt();
        stream.readVInt();
        stream.readVInt();
    }
}
