namespace Supercell.Laser.Logic.Command.Home;
public sealed class SelectSkinCommand : LogicCommand
{
    public override int CommandType => 506;

    // 506: DataReference of the skin, VInt slot. Decoder 0xee20d0.
    public override void Execute(Stream stream, HomeMode home)
    {
        ClientAvatar player = home.Avatar;
        var reference = stream.readDataReference();
        int slot = stream.readVInt();
        if (slot != 0 || reference[0] != Csv.Class.skin || reference[1] < 0 || (int)(reference[1]) >= Csv.skins().size())
            return;
        int character = Csv.skinCharacter(reference[1]);
        var skin = Csv.skins()[reference[1]];
        if (character < 0 || skin.disabled || !player.Home.OwnsBrawler(character) || !player.Home.OwnsSkin(skin))
            return;
        player.Home.SelectedSkins[character] = reference[1];
        home.Listener.AvatarChanged(player);
    }
}
