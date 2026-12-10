namespace Supercell.Laser.Logic.Message.Matchmaking;
public sealed class MatchmakingCancelledMessage : GameMessage
{
    public override int MessageType => 20406;

    public override void Encode()
    {
    }
}
