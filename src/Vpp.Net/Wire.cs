using System.Buffers.Binary;
using System.Text;

namespace Vpp.Net;

/// <summary>
/// VPP Binary API 的线上格式:大端,紧排不对齐.方法名就是 .api 里的类型名.
/// 缓冲区按 <see cref="IVppWire.Size"/> 备好,写不下说明 Size 算错了,会直接越界报错.
/// </summary>
public ref struct WireWriter(Span<byte> buffer)
{
    private Span<byte> _rest = buffer;

    public void U8(byte value) => Take(1)[0] = value;

    public void I8(sbyte value) => Take(1)[0] = (byte)value;

    public void Bool(bool value) => Take(1)[0] = value ? (byte)1 : (byte)0;

    public void U16(ushort value) => BinaryPrimitives.WriteUInt16BigEndian(Take(2), value);

    public void I16(short value) => BinaryPrimitives.WriteInt16BigEndian(Take(2), value);

    public void U32(uint value) => BinaryPrimitives.WriteUInt32BigEndian(Take(4), value);

    public void I32(int value) => BinaryPrimitives.WriteInt32BigEndian(Take(4), value);

    public void U64(ulong value) => BinaryPrimitives.WriteUInt64BigEndian(Take(8), value);

    public void I64(long value) => BinaryPrimitives.WriteInt64BigEndian(Take(8), value);

    public void F64(double value) => BinaryPrimitives.WriteDoubleBigEndian(Take(8), value);

    public void U128(UInt128 value) => BinaryPrimitives.WriteUInt128BigEndian(Take(16), value);

    /// <summary><c>u8 x[len]</c>:长度在别的字段里.</summary>
    public void Bytes(ReadOnlySpan<byte> value) => value.CopyTo(Take(value.Length));

    /// <summary><c>u8 x[n]</c>:不足补 0.</summary>
    public void Bytes(ReadOnlySpan<byte> value, int length) => value.CopyTo(Zeroed(length));

    /// <summary><c>string x[n]</c>:不足补 0.</summary>
    public void String(string? value, int length)
    {
        if (Encoding.UTF8.GetByteCount(value ?? "") > length)
            throw new ArgumentException($"\"{value}\" does not fit in string[{length}]", nameof(value));
        Encoding.UTF8.GetBytes(value ?? "", Zeroed(length));
    }

    /// <summary><c>string x[]</c>:u32 长度加内容.</summary>
    public void String(string? value)
    {
        var length = Encoding.UTF8.GetByteCount(value ?? "");
        U32((uint)length);
        Encoding.UTF8.GetBytes(value ?? "", Take(length));
    }

    /// <summary><c>u16 x[len]</c>.</summary>
    public void U16s(ReadOnlySpan<ushort> values)
    {
        foreach (var value in values)
            U16(value);
    }

    /// <summary><c>u32 x[len]</c>.</summary>
    public void U32s(ReadOnlySpan<uint> values)
    {
        foreach (var value in values)
            U32(value);
    }

    public void Write<T>(T value)
        where T : IVppWire
        => value.Write(ref this);

    /// <summary><c>T x[len]</c>.</summary>
    public void Items<T>(ReadOnlySpan<T> values)
        where T : IVppWire
    {
        foreach (var value in values)
            value.Write(ref this);
    }

    /// <summary><c>T x[n]</c>:不足的用空值补齐.</summary>
    public void Items<T>(ReadOnlySpan<T> values, int length)
        where T : struct, IVppWire
    {
        if (values.Length > length)
            throw new ArgumentException($"{values.Length} items do not fit in {typeof(T).Name}[{length}]", nameof(values));
        Items(values);
        for (var i = values.Length; i < length; i++)
            default(T).Write(ref this);
    }

    public static int SizeOf<T>(T value)
        where T : IVppWire
        => value.Size;

    public static int SizeOf<T>(ReadOnlySpan<T> values)
        where T : IVppWire
    {
        var size = 0;
        foreach (var value in values)
            size += value.Size;
        return size;
    }

    private Span<byte> Take(int count)
    {
        var field = _rest[..count];
        _rest = _rest[count..];
        return field;
    }

    /// <summary>缓冲区是借来的,不会全写满的字段要先清掉.</summary>
    private Span<byte> Zeroed(int count)
    {
        var field = Take(count);
        field.Clear();
        return field;
    }
}

/// <summary><see cref="WireWriter"/> 的反面,直接读收到的那块内存.消息比定义短就报错,不会读出半截的值.</summary>
public ref struct WireReader(ReadOnlySpan<byte> data)
{
    private ReadOnlySpan<byte> _rest = data;

    public byte U8() => Take(1)[0];

    public sbyte I8() => (sbyte)Take(1)[0];

    public bool Bool() => Take(1)[0] != 0;

    public ushort U16() => BinaryPrimitives.ReadUInt16BigEndian(Take(2));

    public short I16() => BinaryPrimitives.ReadInt16BigEndian(Take(2));

    public uint U32() => BinaryPrimitives.ReadUInt32BigEndian(Take(4));

    public int I32() => BinaryPrimitives.ReadInt32BigEndian(Take(4));

    public ulong U64() => BinaryPrimitives.ReadUInt64BigEndian(Take(8));

    public long I64() => BinaryPrimitives.ReadInt64BigEndian(Take(8));

    public double F64() => BinaryPrimitives.ReadDoubleBigEndian(Take(8));

    public UInt128 U128() => BinaryPrimitives.ReadUInt128BigEndian(Take(16));

    public byte[] Bytes(int count) => Take(count).ToArray();

    /// <summary><c>string x[n]</c>:到第一个 0 为止.</summary>
    public string String(int length)
    {
        var field = Take(length);
        var end = field.IndexOf((byte)0);
        return Encoding.UTF8.GetString(end < 0 ? field : field[..end]);
    }

    /// <summary><c>string x[]</c>.</summary>
    public string String() => Encoding.UTF8.GetString(Take(checked((int)U32())));

    public ushort[] U16s(int count)
    {
        var values = count == 0 ? [] : new ushort[count];
        for (var i = 0; i < count; i++)
            values[i] = U16();
        return values;
    }

    public uint[] U32s(int count)
    {
        var values = count == 0 ? [] : new uint[count];
        for (var i = 0; i < count; i++)
            values[i] = U32();
        return values;
    }

    public T Read<T>()
        where T : IVppWire<T>
        => T.Read(ref this);

    public T[] Items<T>(int count)
        where T : IVppWire<T>
    {
        if (count == 0)
            return [];
        var items = new T[count];
        for (var i = 0; i < count; i++)
            items[i] = T.Read(ref this);
        return items;
    }

    private ReadOnlySpan<byte> Take(int count)
    {
        if ((uint)count > (uint)_rest.Length)
            throw new VppApiException($"message is shorter than its definition: need {count} more bytes, {_rest.Length} left");
        var field = _rest[..count];
        _rest = _rest[count..];
        return field;
    }
}
