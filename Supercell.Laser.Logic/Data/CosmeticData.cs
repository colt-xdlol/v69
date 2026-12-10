namespace Supercell.Laser.Logic.Data;

public class CosmeticData
{
    public int id = 0;
    public string name = "";
    public bool disabled = false;
    public CosmeticData()
    {
    }

    public CosmeticData(int a0, string a1, bool a2)
    {
        id = a0;
        name = a1;
        disabled = a2;
    }
}
