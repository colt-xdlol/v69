using System.Security.Cryptography;
using Supercell.Laser.Titan.Cryptography;
namespace Supercell.Laser.Titan.Cryptography;
public static class KeyPair
{
    public static byte[] Public
    {
        get; private set;
    }
    public static byte[] Secret
    {
        get; private set;
    }
    public static void Load(string path)
    {
        if (File.Exists(path))
        {
            Secret = Convert.FromHexString(File.ReadAllText(path).Trim());
            if (Secret.Length != 32)
                throw new InvalidDataException("Invalid server key");
        }
        else
        {
            Secret = RandomNumberGenerator.GetBytes(32);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllText(path, Convert.ToHexString(Secret).ToLowerInvariant() + "\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
        Public = TweetNaCl.CryptoScalarmultBase(Secret);
    }
}
