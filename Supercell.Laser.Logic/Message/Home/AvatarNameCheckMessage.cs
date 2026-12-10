namespace Supercell.Laser.Logic.Message.Home;
public sealed class AvatarNameCheckMessage(bool accepted, string name = "") : GameMessage
{
    public override int MessageType => 20300;

    public override void Encode()
    {
        Writer w = new(Stream);
        w.boolean(!accepted);
        w.int_(accepted ? 0 : 1);
        // V70 passes this string to the confirmation dialog as the approved name.
        w.str(accepted ? name : "");
    }
}
