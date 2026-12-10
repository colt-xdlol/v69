namespace Supercell.Laser.Logic.Message.Matchmaking;
public sealed class MatchmakingStatusMessage(int secondsLeft, int found, int max) : GameMessage
{
    public override int MessageType => 20405;
    public override int Version => 0;

    public override void Encode()
    {
        Writer w = new(Stream);
        w.int_(secondsLeft);
        w.int_(found); // Players found for this mode.
        w.int_(max);
        w.int_(0);
        w.int_(0);
        w.boolean(true);
    }
}
