using System.Security.Cryptography;
using System.Text;

namespace Supercell.Laser.Server.Diagnostics;
public static class SelfTest
{
    static int assertions;
    static void Assert(bool value, string name)
    {
        assertions++;
        if (!value)
            throw new Exception("Self-test failed: " + name);
    }

    static void Same(byte[] a, byte[] b, string name) => Assert(a.SequenceEqual(b), name);
    static void Reject(Action action, string name)
    {
        try
        {
            action();
        }
        catch (CryptographicException)
        {
            Assert(true, name);
            return;
        }

        throw new Exception("Accepted invalid data: " + name);
    }

    public static int Run()
    {
        Streams();
        Crypto();
        Packets();
        Simulation();
        HomeSystemSelfTest.Run(Assert);
        HandshakeSelfTest.Run(Assert);
        OnlineRoomSelfTest.Run(Assert);
        Console.WriteLine($"PASS: {assertions} assertions (C++ packet/crypto oracles, Pepper 19/20, streams, CSV, combat)");
        return 0;
    }

    static void Streams()
    {
        int[] values =
        {
            0,
            1,
            -1,
            63,
            64,
            -64,
            127,
            128,
            8191,
            -8192,
            int.MinValue,
            int.MaxValue
        };
        foreach (int v in values)
        {
            var s = new Stream();
            s.writeVInt(v);
            Assert(new Stream(s.buffer.ToArray()).readVInt() == v, "VInt " + v);
        }

        var r = new Random(70);
        for (int i = 0; i < 10000; i++)
        {
            int v = r.Next(int.MinValue, int.MaxValue);
            var s = new Stream();
            s.writeVInt(v);
            Assert(new Stream(s.buffer.ToArray()).readVInt() == v, "Random VInt");
        }

        var b = new BitWriter();
        b.intValue(-123, 15);
        b.positiveVInt(1222, 4);
        b.boolean(true);
        var br = new BitReader(b.finish());
        Assert(br.intValue(15) == -123 && br.positiveVInt(4) == 1222 && br.boolean(), "Bits");
        var malformed = new BitReader(Array.Empty<byte>());
        malformed.positiveInt(5);
        Assert(malformed.truncated, "Truncated bits");
        var n = new Nonce(Enumerable.Repeat((byte)255, 24).ToArray());
        Assert(!n.Increment(), "Nonce exhaustion");
    }

    static void Crypto()
    {
        byte[] sk = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray(), pk = new byte[32];
        pk[0] = 9;
        byte[] nonce = Enumerable.Range(0, 24).Select(i => (byte)i).ToArray(), message = Enumerable.Range(0, 257).Select(i => (byte)i).ToArray();
        var key = Box.Derive(pk, sk, true);
        Same(key, Convert.FromHexString("13d9498d485c8ee2560d4d341fcb9a0b3214a0c410e2885dbdd2f38a5c25ffc0"), "C++ HSalsa19 shared key");
        Same(Box.Seal(message, nonce, key, true), Convert.FromHexString("2c71cd94b4820813c7638a22d4ba1893fdd8670642b84eb4adc8f92643533135165d191519d1a99fecf388b6489532a5a18e46cc1321388c55510678e561a2f206c742ae5fd52782b86aa8c0dbeab36c3d12f07fb2adb2d18445407f8838910ac33a9bc6f3676125dc279f79d20c9b29c402d4f083087b7d4f274b6817c68541e89baaa55ad20f4edac77fdbf114bf238bdd04a2042da575257f79013b35914eb5307330d184a638951ee4c3c67e6b03c1fbf633c3518ec4f40e366dfb59bf72465f8a3ad5f7192bf5902e1925b4cc13d1d408bd00a79a717f616f1efb3557cb94f15830f0021a4f861f0b8cfd3b5ea65458b7b5a5f01282f3f5b3e39c4261058c8d793730a79356d9ce5a5baf9fcc8db5"), "C++ XSalsa19 ciphertext");
        Same(Box.Seal(message, nonce, key, false), Convert.FromHexString("e00fd22e9254cf54274cfc38940d482884572c8fe06c2e53e94e4c709fe412c380d8ce24ff037396ab0e0ce9337ff9faab3986cee12015e70111b9e5fdabe21f1ef74061f2bca5b9a2ef9dc1954fd313e15886b738b1b58e59d8251d2c39bfe403f18c5f8c167d9a488922430ec413411f720c3734b0d759473540bc56c91182fa6b4d883f73d2622ff4e9b60222ee1a276eb0263b758995696037411746336159aa5920aee9d383a2175b42c365162c33fda090c0796165d0d38862067e29aa86545141dc632c535bd4c7e437a31b3f1fc7adab81912e8a5078bbb1409983e2efbc541262f3207d1337fcfb2dfe68fdbff4b1f5811f818b82166580ff38db239b41cd55cdf4c7f5a4113478cc67a71b92"), "libsodium XSalsa20 ciphertext");
        Same(Nonce.Hash(Encoding.UTF8.GetBytes("abc")), Convert.FromHexString("56a17e38cc371a46b12c32f18e0c61de2a84e9c2555b114e"), "BLAKE2b-192");
        Same(Nonce.Hash(Encoding.UTF8.GetBytes("abc"), 32), Convert.FromHexString("bddd813c634239723171ef3fee98579b94964e3bb1cb3e427262c8c068d52319"), "BLAKE2b-256");
        string dir = Path.Combine(Path.GetTempPath(), "bsa-test-" + Guid.NewGuid());
        string path = Path.Combine(dir, "server.key");
        try
        {
            KeyPair.Load(path);
            var original = KeyPair.Public.ToArray();
            KeyPair.Load(path);
            Same(original, KeyPair.Public, "Persistent key");
            foreach (bool client in new[]
            {
                true,
                false
            }

            )
                foreach (bool echo in new[]
                {
                    true,
                    false
                }

                )
                    Handshake(client, echo);
        }
        finally
        {
            File.Delete(path);
            Directory.Delete(dir);
        }
    }

    static void Handshake(bool client, bool echo)
    {
        using var pepper = new Pepper();
        Same(pepper.Decrypt(10100, new byte[] { 1 }), new byte[] { 1 }, "ClientHello");
        Same(pepper.Encrypt(20100, pepper.Session), pepper.Session, "ServerHello");
        byte[] secret = RandomNumberGenerator.GetBytes(32), pk = Supercell.Laser.Titan.Cryptography.TweetNaCl.CryptoScalarmultBase(secret);
        var shared = Box.Derive(KeyPair.Public, secret, client);
        var sn = Nonce.Random();
        byte[] auth = Encoding.UTF8.GetBytes("auth payload");
        byte[] prefix = echo ? pepper.Session : new byte[]
        {
            2,
            9,
            8
        };
        byte[] login = pk.Concat(Box.Seal(prefix.Concat(sn.Bytes).Concat(auth).ToArray(), Nonce.Derive(pk, KeyPair.Public).Bytes, shared, client)).ToArray();
        Same(pepper.Decrypt(10101, login), auth, "Login " + client);
        byte[] reply = Encoding.UTF8.GetBytes("auth ok");
        var opened = Box.Open(pepper.Encrypt(20104, reply), Nonce.Derive(pk, KeyPair.Public, sn).Bytes, shared, client);
        var rn = new Nonce(opened[..24]);
        byte[] key = opened[24..56];
        Same(opened[56..], reply, "LoginOk");
        sn.Increment();
        byte[] input = Box.Seal(auth, sn.Bytes, key, client);
        Same(pepper.Decrypt(14102, input), auth, "Encrypted input");
        rn.Increment();
        Same(Box.Open(pepper.Encrypt(24101, reply), rn.Bytes, key, client), reply, "Encrypted output");
        Reject(() => pepper.Decrypt(14102, input), "Replay");
        sn.Increment();
        sn.Increment();
        byte[] bad = Box.Seal(auth, sn.Bytes, key, client);
        bad[^1] ^= 1;
        Reject(() => pepper.Decrypt(14102, bad), "Tamper");
        Reject(() => pepper.Decrypt(10101, login), "Repeated login");
    }

    static void Packets()
    {
        Csv.load(Configuration.Instance.Network.AssetsDir);
        ClientAvatar p = new()
        {
            Home = Resources.CreateHome(),
            Id = 0x123456789abcdefUL,
            Name = "Тест",
            Token = "test",
            Trophies = 321,
            Gems = 777
        };
        p.Home.SelectedBrawler = 0;
        p.Home.SelectedBrawlerCard = 0;
        p.Home.Thumbnail = 3;
        p.Home.FavoriteBrawler = 1;
        p.Home.Team.AddRange(new[] { 0, 1, 2 });
        p.Home.OfferBundles.Clear();
        p.Home.OfferBundles.Add(new OfferBundle { OfferId = 0, Title = "1000 гемов", Cost = 0, MaxPurchases = 0, Items = new[] { new LogicGemOffer(ShopItem.Gems, 1000) } });
        p.Home.SelectedSkins[0] = 0;
        p.Home.BattleCards[-1] = new();
        p.Home.BattleCards[-1].items[0] = new[]
        {
            28,
            3
        };
        p.Home.BattleCards[-1].flags[0] = true;
        // First event: Bounty; lobby theme: Brawlidays26.
        // Offer ID at +0x48 and billing package -1 (gem offer), checked against libg.so's
        // purchase validation by Tests/ClientProtocol/verify_rewards_native.py.
        // Progression skins (ObtainType 9) are not owned: the client crashes loading them.
        CheckPacket("24101", "36fdb359fca2404756c0afe8be45abb9602d17904c0e68112c97586a2e73c04f", p);
        CheckPacket("24113", "685538c1b78b4eaf43e9c713716678e0d05b0c29213ada191c5e03e8d236e610", p);
        // Corrected V70 intro portraits and bot display; differs from the historical C++ encoder.
        // Independently checked with libg.so by Tests/ClientProtocol/verify_battle_native.py.
        CheckPacket("20559", "fa11443eccbe773b1fcf7fa570c34ae8b046e6860c931b1eb1a79c9eaf67acac", p);
        CheckPacket("vision", "b03a0f6b08ec58084f345c1bc7a9d6168899a9f05319ddf0163dc7328e9f9020", p);
        var message = new PlayerProfileMessage(p);
        Same(message.GetPayload(), message.GetPayload(), "Repeated message encoding");
    }

    static void CheckPacket(string id, string hash, ClientAvatar player)
    {
        byte[] body;
        if (id == "vision")
        {
            var duel = new Duel
            {
                width = 21,
                height = 33,
                rounds = 5
            };
            duel.heroes[1].character = 1;
            body = BattleEncoding.gameObjects(duel).finish();
        }
        else
        {
            GameMessage message = id switch
            {
                "24101" => new OwnHomeDataMessage(player),
                "24113" => new PlayerProfileMessage(player),
                "20559" => new StartLoadingMessage(player, player.Home.Team, new() { 0, 0, 0 }, 34, Csv.firstLocation("TagTeam"), new BattleRules()),
                _ => throw new ArgumentException(id)
            };
            body = message.GetPayload();
        }

        string actual = Convert.ToHexString(SHA256.HashData(body)).ToLowerInvariant();
        Assert(actual == hash, $"Packet {id}: expected {hash}, actual {actual}");
    }

    static void Simulation()
    {
        var h = BattleSimulation.makeHero(0, -1, 3000, 3000, new BattleRules());
        Assert(h.hp == Csv.characters()[0].hitpoints * 2, "Power-level stats");
        foreach (var brawler in Csv.brawlers())
        {
            var data = Csv.characters()[brawler.character];
            if (!data.disabled && !data.lockedForChronos)
                Assert(Csv.skins()[BattleSimulation.battleSkin(brawler.character, -1)].name ==
                    Csv.table(Csv.Class.character).value(brawler.character, "DefaultSkin"),
                    $"Default battle skin: {data.name}");
        }
        for (int character = 0; character < 3; character++)
        {
            int skin = BattleSimulation.battleSkin(character, -1);
            Assert(Csv.skinCharacter(skin) == character, "Default battle skin belongs to brawler");
            Assert(BattleSimulation.makeHero(character, -1, 3000, 3000, new BattleRules()).skin == skin,
                "Loading and simulation use the same default skin");
            Assert(BattleSimulation.battleSkin(character, int.MaxValue) == skin, "Invalid skin falls back to default");
            if (character != 0)
                Assert(BattleSimulation.battleSkin(character, h.skin) == skin, "Foreign skin falls back to default");
        }
        var d = new Duel
        {
            width = 21,
            height = 33,
            rounds = 5
        };
        d.map = new MapData("test", 21, 33, new Vec<string>(Enumerable.Repeat(new string('-', 21), 33)));
        d.heroes[0] = h;
        d.heroes[1] = BattleSimulation.makeHero(0, -1, 3000, 3300, new BattleRules());
        d.teams[0] = new()
        {
            0
        };
        d.teams[1] = new()
        {
            0
        };
        BattleSimulation.fire(d, 0, new Input { x = 0, y = 300 }, false);
        Assert(d.shots.Count > 0 && h.ammo == 2000, "Weapon consumes ammo");
        for (int i = 0; i < 100; i++)
        {
            BattleSimulation.combat(d);
            d.tick++;
        }

        Assert(d.heroes[1].hp < d.heroes[1].maxHp, "Projectile damage");
        BattleSimulation.damage(d, 0, 999999, false);
        Assert(d.winner == 0 && d.result.won, "Duel victory");
        var truncated = new Duel();
        ClientInputDecoder.Decode(truncated, new byte[] { 0 });
        Assert(truncated.inputs.Count == 0, "Reject truncated input");
    }
}
