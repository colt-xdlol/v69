namespace Supercell.Laser.Logic.Command.Home;

// 535 LogicClaimTailRewardCommand. V70 decoder 0xecec24 reads two VInts, as
// v64; v64 accepts the command without giving a reward, and so does this port.
public sealed class ClaimTailRewardCommand : LogicCommand
{
    public override int CommandType => 535;

    public override void Execute(Stream stream, HomeMode home)
    {
        int first = stream.readVInt();
        int second = stream.readVInt();
        home.Listener.Info($"Brawl Pass tail claim ignored as in v64: {first}, {second}, player={home.Avatar.Id}");
    }
}
