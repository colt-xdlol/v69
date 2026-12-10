namespace Supercell.Laser.Logic.Message;
public abstract class GameMessage
{
    public abstract int MessageType
    {
        get;
    }
    public virtual int Version => 0;
    public Stream Stream { get; private set; } = new();

    public abstract void Encode();
    public byte[] GetPayload()
    {
        Stream = new Stream();
        Encode();
        return Stream.buffer.ToArray();
    }
}
