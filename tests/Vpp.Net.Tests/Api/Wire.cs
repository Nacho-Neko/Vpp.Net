using System.Reflection;

namespace Vpp.Net.Tests.Api;

/// <summary>DTO 的编码都是显式接口实现,测试里经这里调.</summary>
internal static class Wire
{
    public static byte[] Encode(IVppWire value)
    {
        var bytes = new byte[value.Size];
        var writer = new WireWriter(bytes);
        value.Write(ref writer);
        return bytes;
    }

    public static T Decode<T>(byte[] bytes)
        where T : IVppWire<T>
    {
        var reader = new WireReader(bytes);
        return T.Read(ref reader);
    }

    /// <summary>连接收到回复时的读法:context 之后的全部内容,连 retval 一起.</summary>
    public static (T Reply, int Retval) DecodeReply<T>(byte[] bytes)
        where T : IVppReply<T>
    {
        var reader = new WireReader(bytes);
        var reply = T.ReadReply(ref reader, out var retval);
        return (reply, retval);
    }

    public static IVppWire Decode(Type type, byte[] bytes)
        => (IVppWire)typeof(Wire).GetMethod(nameof(Decode), 1, BindingFlags.Public | BindingFlags.Static, [typeof(byte[])])!
            .MakeGenericMethod(type).Invoke(null, [bytes])!;
}
