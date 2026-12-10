namespace Supercell.Laser.Server.Networking.UDP;
public sealed class BattleSession : Duel
{
    public IPEndPoint peer;
    public bool hasPeer;
    public bool reported;
    public long lastPacket = Environment.TickCount64;
}
