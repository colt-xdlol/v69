namespace Supercell.Laser.Server.Database;
public static class PlayerSerializer
{
    public static string Skins(Map<int, int> skins) => string.Join(',', skins.Select(x => $"{x.Key}:{x.Value}"));
    public static Map<int, int> Decode(string s)
    {
        Map<int, int> m = new();
        foreach (var p in s.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var a = p.Split(':');
            m[int.Parse(a[0])] = int.Parse(a[1]);
        }

        return m;
    }

    public static string Cards(Map<int, BattleCard> cards) => string.Join(';', cards.Select(x => $"{x.Key}:" + string.Join(',', Enumerable.Range(0, 5).SelectMany(i => new[] { x.Value.items[i][0], x.Value.items[i][1], x.Value.flags[i] ? 1 : 0 }))));
    public static Map<int, BattleCard> DecodeCards(string s)
    {
        Map<int, BattleCard> m = new();
        foreach (var entry in s.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var a = entry.Split(':');
            var n = a[1].Split(',').Select(int.Parse).ToArray();
            var c = new BattleCard();
            for (int i = 0; i < 5 && i * 3 + 2 < n.Length; i++)
            {
                c.items[i] = new[]
                {
                    n[i * 3],
                    n[i * 3 + 1]
                };
                c.flags[i] = n[i * 3 + 2] != 0;
            }

            m[int.Parse(a[0])] = c;
        }

        return m;
    }
}
