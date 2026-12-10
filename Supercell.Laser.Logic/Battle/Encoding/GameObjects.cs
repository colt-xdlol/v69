namespace Supercell.Laser.Logic.Battle.Encoding;
public static partial class BattleEncoding
{
    public static BitWriter gameObjects(Duel d) => Arena.V69BattleEncoding.DuelFrame(d);
}
