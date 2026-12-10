using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Server.Logic;
public sealed class HomeGameListener(Connection connection = null) : IHomeGameListener
{
    public void AvatarChanged(ClientAvatar avatar) => V69PlayerRepository.SaveProfile(avatar);
    public bool PurchaseOffer(ClientAvatar avatar, int offerId) => V69PlayerRepository.PurchaseOffer(avatar, offerId);

    public void ClaimReward(ClientAvatar avatar, string description, Func<ClientAvatar, RewardLogic.Claim> claim)
    {
        var result = V69PlayerRepository.ClaimReward(avatar, claim);
        string line = $"Reward claim {description}: {result.Status}, {result.Reason}, player={avatar.Id}";
        if (result.Status == RewardLogic.Status.Claimed) Logger.Info(line);
        else Logger.Warning(line);
        // The client waits for the delivery to finish its claim animation; an
        // unsupported reward gets an empty one and stays unclaimed on the server.
        if (result.Message != null) connection?.Send(result.Message);
        if (result.Refresh != null) connection?.Send(result.Refresh);
    }

    public void Send(GameMessage message) => connection?.Send(message);
    public void Info(string message) => Logger.Info(message);
    public void Warning(string message) => Logger.Warning(message);
}
