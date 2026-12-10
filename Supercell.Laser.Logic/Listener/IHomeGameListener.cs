namespace Supercell.Laser.Logic.Listener;
public interface IHomeGameListener
{
    void AvatarChanged(ClientAvatar avatar);
    bool PurchaseOffer(ClientAvatar avatar, int offerId);
    // Runs a reward claim on the stored account state, persists a successful
    // claim atomically and sends the resulting delivery to the client.
    void ClaimReward(ClientAvatar avatar, string description, Func<ClientAvatar, Supercell.Laser.Logic.Home.Rewards.RewardLogic.Claim> claim);
    void Send(Supercell.Laser.Logic.Message.GameMessage message);
    void Info(string message);
    void Warning(string message);
}
