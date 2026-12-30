using System.Runtime.InteropServices;

namespace Gmulator.Shared;

public class EmuState
{
    public const string Version = "1.60";

    public static void WriteArray<T>(BinaryWriter bw, T[] value) where T : unmanaged
    {
        var b = MemoryMarshal.AsBytes(value.AsSpan());
        bw.Write(b);
    }

    public static T[] ReadArray<T>(BinaryReader br, int size) where T : unmanaged
    {
        T[] value = new T[size];
        var b = MemoryMarshal.AsBytes(value.AsSpan());
        br.Read(b);
        return value;
    }
}
