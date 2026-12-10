namespace Supercell.Laser.Logic.Home;
public sealed class HomeMode(ClientAvatar avatar, IHomeGameListener listener)
{
    public ClientAvatar Avatar { get; } = avatar;
    public IHomeGameListener Listener { get; } = listener;
    public ClientHome Home => Avatar.Home;

    public void ExecuteTurn(byte[] payload)
    {
        Stream stream = new(payload);
        stream.readBoolean();
        stream.readVInt();
        int count = stream.readVInt();
        if (count < 0 || count > 128)
            throw new InvalidDataException("Invalid home command count");
        for (int i = 0; i < count; i++)
        {
            int type = stream.readVInt();
            // The client echoes server commands (201, 203) in its turn. Their body
            // precedes the common header (V70 0xef3d18), so skip them as a whole;
            // otherwise the rest of the turn, e.g. the next claim, would be lost.
            if (ServerCommandEcho.Skip(type, stream))
                continue;
            stream.readVInt();
            stream.readVInt();
            stream.readLogicLong();
            var command = CommandFactory.Create(type);
            if (command == null)
            {
                Listener.Warning($"Unhandled home command {type}");
                return;
            }

            command.Execute(stream, this);
        }
    }
}
