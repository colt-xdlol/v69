namespace Supercell.Laser.Logic.Message.Battle;
public sealed class VisionUpdateMessage(Duel duel) : GameMessage
{
    public override int MessageType => 24109;

    public override void Encode()
    {
        Stream.writeVInt(duel.tick);
        Stream.writeVInt(-1);
        Stream.writeVInt(Math.Max(0, duel.handled));
        Stream.writeVInt(0);
        Stream.writeVInt(0);
        Stream.writeVInt(0);
        Stream.writeBoolean(false);
        Stream.writeBoolean(false);
        Stream.writeBoolean(false);
        Stream.writeBytes(BattleEncoding.gameObjects(duel).finish());
    }
}
