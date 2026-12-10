namespace Supercell.Laser.Logic.Data;

public class LocationData
{
    public int id = 0;
    public string name = "";
    public string mode = "";
    public string map = "";
    public bool disabled = false;
    public LocationData()
    {
    }

    public LocationData(int a0, string a1, string a2, string a3, bool a4)
    {
        id = a0;
        name = a1;
        mode = a2;
        map = a3;
        disabled = a4;
    }
}
