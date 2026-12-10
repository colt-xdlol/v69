namespace Supercell.Laser.Logic.Message.Home;
public sealed class AvatarNameChangedMessage(ClientAvatar player) : GameMessage
{
    public override int MessageType => 24111;

    public override void Encode()
    {
        Writer w = new(Stream);
        w.vint(201);
        w.str(player.Name);
        w.vint(0); // Name change cost.
        w.str("");
        w.vint(0); // Sequence.
        w.vint(0);
        w.vint(0);
        w.logicLong(player.HighId, player.LowId);
    }
}
