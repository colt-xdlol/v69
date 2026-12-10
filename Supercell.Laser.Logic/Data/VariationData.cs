namespace Supercell.Laser.Logic.Data;

public class VariationData
{
    public int id = 0;
    public string name = "";
    public int rounds = 0;
    public int teamSize = 0;
    public int teamCount = 0;
    public VariationData()
    {
    }

    public VariationData(int a0, string a1, int a2, int a3, int a4)
    {
        id = a0;
        name = a1;
        rounds = a2;
        teamSize = a3;
        teamCount = a4;
    }
}
