using System.Text;
using System.Globalization;

namespace Supercell.Laser.Server.Logic;
public static class AvatarNameHandler
{
    static bool TryRead(byte[] payload, bool changing, out string name)
    {
        name = "";
        try
        {
            var reader = new Stream(payload);
            int length = reader.readInt();
            if (length <= 0 || length > 60 || length > payload.Length - reader.offset)
                return false;
            name = new UTF8Encoding(false, true).GetString(payload, reader.offset, length);
            reader.offset += length;
            if (changing) reader.readBoolean();
            // Reject invisible controls, including bidi overrides and zero-width names.
            if (name.Any(c => char.IsControl(c) || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format))
                return false;
            name = name.Trim().Normalize(NormalizationForm.FormC);
            return name.Length > 0 && Encoding.UTF8.GetByteCount(name) <= 60;
        }
        catch (Exception e) when (e is EndOfStreamException or ArgumentException)
        {
            return false;
        }
    }
    public static void Check(byte[] payload, Connection connection)
    {
        bool accepted = TryRead(payload, false, out string name);
        connection.Send(new AvatarNameCheckMessage(accepted, name));
    }
    public static void Change(byte[] payload, Connection connection, ClientAvatar avatar)
    {
        if (!TryRead(payload, true, out string name))
        {
            connection.Send(new AvatarNameFailedMessage());
            return;
        }

        V69PlayerRepository.SaveName(avatar.Id, name);
        avatar.Name = name;
        connection.Send(new AvatarNameChangedMessage(avatar));
    }
}
