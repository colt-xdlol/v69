namespace Supercell.Laser.Logic.Message.Login;
public sealed class LoginOkMessage(ClientAvatar player) : GameMessage
{
    public override int MessageType => 20104;
    public override int Version => 1;

    public override void Encode()
    {
        Writer w = new(Stream);
        w.long_(player.HighId, player.LowId);
        w.long_(player.HighId, player.LowId);
        w.str(player.Token);
        w.str(null);
        w.str(null);
        w.int_(69);
        w.int_(229);
        w.int_(1);
        w.str("dev");
        w.int_(0);
        w.int_(0);
        w.int_(0);
        w.str(null);
        w.str(null);
        w.str(null);
        w.int_(0);
        w.str(null);
        w.str("RU");
        w.str(null);
        w.int_(0);
        w.str(null);
        w.int_(2);
        w.str("https://game-assets.brawlstarsgame.com");
        w.str("http://a678dbc1c015a893c9fd-4e8cc3b1ad3a3c940c504815caefa967.r87.cf2.rackcdn.com");
        w.int_(2);
        w.str("https://event-assets.brawlstars.com");
        w.str("https://24b999e6da07674e22b0-8209975788a0f2469e68e84405ae4fcf.ssl.cf2.rackcdn.com/event-assets");
        w.vint(0);
        w.str(null);
        w.boolean(true);
        w.boolean(false);
        for (int i = 0; i < 5; i++) w.str(null);
        for (int i = 0; i < 5; i++) w.boolean(false);
    }
}
