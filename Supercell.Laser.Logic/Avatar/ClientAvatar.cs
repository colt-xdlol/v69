namespace Supercell.Laser.Logic.Avatar;

public sealed class ClientAvatar
{
    public ulong Id
    {
        get; set;
    }
    public string Token { get; set; } = "";
    public string Name { get; set; } = "";
    public int Trophies
    {
        get; set;
    }
    public int Gems
    {
        get; set;
    }
    // Highest trophies ever reached: Trophy World milestones unlock by it.
    public int HighestTrophies { get; set; }
    // Wallet resources (resources.csv rows 8, 22 and 23), granted by reward drops.
    public int Coins { get; set; }
    public int PowerPoints { get; set; }
    public int Blings { get; set; }
    // Vault keys (resources.csv rows 27-30): resource, brawler, skin and buddy.
    public int[] VaultKeys { get; } = new int[4];
    public ClientHome Home { get; set; } = new();

    public int HighId => (int)(Id >> 32);
    public int LowId => (int)Id;
}
