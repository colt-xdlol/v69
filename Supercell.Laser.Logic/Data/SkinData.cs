namespace Supercell.Laser.Logic.Data;

public class SkinData
{
    public Vec<int> projectiles = new();
    public int id = 0;
    public string name = "";
    public int character = 0;
    public bool disabled = false;
    public SkinData()
    {
    }

    public SkinData(Vec<int> a0, int a1, string a2, int a3, bool a4)
    {
        projectiles = a0;
        id = a1;
        name = a2;
        character = a3;
        disabled = a4;
    }
}
