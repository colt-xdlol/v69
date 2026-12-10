namespace Supercell.Laser.Logic.Data;

public class MapData
{
    public string name = "";
    public int width = 0;
    public int height = 0;
    public Vec<string> rows = new();
    public MapData()
    {
    }

    public MapData(string a0, int a1, int a2, Vec<string> a3)
    {
        name = a0;
        width = a1;
        height = a2;
        rows = a3;
    }
}
