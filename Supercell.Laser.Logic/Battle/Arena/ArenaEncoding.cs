namespace Supercell.Laser.Logic.Battle.Arena;
public static class ArenaEncoding
{
    public static bool SupportsCharacter(int id) => V69BattleEncoding.SupportsCharacter(id);
    public static byte[] Frame(ArenaBattle battle, ArenaHero own) => V69BattleEncoding.Frame(battle, own);
}
