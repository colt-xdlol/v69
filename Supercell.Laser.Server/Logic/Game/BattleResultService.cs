namespace Supercell.Laser.Server.Logic.Game;
public static class BattleResultService
{
    static readonly int[] soloRewards = { 13, 10, 8, 5, 2, 0, -2, -4, -8, -10 };
    public static int TrophyChange(int before, bool? won, int rank = 0)
    {
        if (rank != 0)
        {
            if (rank < 1 || rank > soloRewards.Length) throw new ArgumentOutOfRangeException(nameof(rank));
            return soloRewards[rank - 1];
        }
        if (won == null) return 0;
        var brackets = Configuration.Instance.Trophies.Brackets;
        var bracket = brackets.FirstOrDefault(b => before < b.Below) ?? brackets.LastOrDefault();
        return bracket == null ? 0 : won.Value ? bracket.Win : bracket.Loss;
    }

    // Brawl Pass tokens for one rated battle. Showdown places 1-4 count as a win.
    public static int PassTokens(bool? won, int rank = 0)
    {
        var pass = Configuration.Instance.Pass;
        bool win = rank != 0 ? rank is >= 1 and <= 4 : won == true;
        return Math.Max(0, pass.TokensPerBattle) + (win ? Math.Max(0, pass.TokensPerWin) : 0);
    }

    // Mirrors a stored battle reward on the session's avatar.
    public static void ApplyToAvatar(ClientAvatar avatar, (int Before, int After) reward, int tokens)
    {
        avatar.Trophies = reward.After;
        avatar.HighestTrophies = Math.Max(avatar.HighestTrophies, reward.After);
        avatar.Home.PassTokens += tokens;
    }

    public static void Complete(Connection connection, ClientAvatar avatar, Result result)
    {
        var config = Configuration.Instance;
        int tokens = PassTokens(result.won);
        var reward = V69PlayerRepository.ApplyBattleReward(avatar.Id, Guid.NewGuid(), before => TrophyChange(before, result.won),
            tokens, avatar.Home.PassSeason);
        int before = reward.Before;
        ApplyToAvatar(avatar, reward, tokens);
        connection.Send(new BattleEndMessage(avatar, result, before, config.Battle.BotBrawler, config.Battle.Rules));
    }
}
