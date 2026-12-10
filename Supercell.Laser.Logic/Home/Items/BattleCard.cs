namespace Supercell.Laser.Logic.Home.Items;
public sealed class BattleCard
{
    public int[][] items = Enumerable.Range(0, 5).Select(_ => new int[2]).ToArray();
    public bool[] flags = new bool[5];
}
