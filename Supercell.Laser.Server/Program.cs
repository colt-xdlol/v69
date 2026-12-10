namespace Supercell.Laser.Server;
public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            Logger.Initialize();
            return MenuGateway.Run(args);
        }
        catch (Exception e)
        {
            Logger.Fatal(e, "V69 menu server failed");
            return 1;
        }
    }
}
