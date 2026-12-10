namespace Supercell.Laser.Titan.Stream;
public class Writer(ByteStream s)
{
    public void int_(int v) => s.writeInt(v);
    public void short_(int v) => s.writeShort(v);
    public void @byte(int v) => s.writeByte(v);
    public void vint(int v) => s.writeVInt(v);
    public void str(string v) => s.writeString(v);
    public void strVInt(string v) => s.writeStringVInt(v);
    public void long_(int a, int b) => s.writeLong(a, b);
    public void logicLong(int a, int b) => s.writeLogicLong(a, b);
    public void boolean(bool v) => s.writeBoolean(v);
    public void hex(string v) => s.writeHex(v);
    public void bytes(IEnumerable<byte> v) => s.writeBytes(v);
    public void dataRef(int a, int b) => s.writeDataReference(a, b);
}
