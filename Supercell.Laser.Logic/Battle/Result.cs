namespace Supercell.Laser.Logic.Battle;
public class Result
{
    public bool won;
    public int brawler;
    public int skin = -1;
    public int variation;
    public Result()
    {
    }

    public Result(bool w, int b, int s, int v)
    {
        won = w;
        brawler = b;
        skin = s;
        variation = v;
    }
}
