namespace Vpp.Net;

/// <summary>能按 VPP 的线上格式写出去的东西.实现由 Vpp.Net.Generators 按字段声明顺序生成.</summary>
public interface IVppWire
{
    /// <summary>写出来占多少字节.</summary>
    int Size { get; }

    void Write(ref WireWriter writer);
}

/// <summary>也读得回来.</summary>
public interface IVppWire<TSelf> : IVppWire
    where TSelf : IVppWire<TSelf>
{
    static abstract TSelf Read(ref WireReader reader);
}

/// <summary>发给 VPP 的消息;字段是 client_index / context 之后的部分.</summary>
public interface IVppMessage : IVppWire
{
    /// <summary>官方消息名加 CRC,如 <c>show_version_51077d14</c>;VPP 的消息表就按它登记.</summary>
    string Id { get; }
}

/// <summary>回复里只有 retval 的请求(.api 里的 <c>autoreply</c>).</summary>
public interface IVppRequest : IVppMessage;

/// <summary>回复里除了 retval 还带东西的请求.</summary>
public interface IVppRequest<TReply> : IVppMessage
    where TReply : IVppReply<TReply>;

/// <summary>一问多答(<c>*_dump</c>):VPP 回若干条 <typeparamref name="TDetails"/>.</summary>
public interface IVppDump<TDetails> : IVppMessage
    where TDetails : IVppReply<TDetails>;

/// <summary>
/// VPP 回来的消息.<c>*_reply</c> 的 retval 一般紧跟在 context 后面,DTO 里不列;
/// 个别消息把它放在别的字段后面,那就在 DTO 里按位置列一个 <c>Retval</c>.<c>*_details</c> 没有 retval.
/// </summary>
public interface IVppReply<TSelf> : IVppWire<TSelf>
    where TSelf : IVppReply<TSelf>
{
    static abstract string Id { get; }

    /// <summary>见 <see cref="VppMessageAttribute.ClientIndex"/>.</summary>
    static virtual bool HasClientIndex => false;

    /// <summary>读 context 之后的全部内容;retval 在哪由消息自己知道,没有的给 0.</summary>
    static abstract TSelf ReadReply(ref WireReader reader, out int retval);
}

/// <summary>VPP Binary API 连接.retval 不是 0 时抛 <see cref="VppApiException"/>.</summary>
public interface IVppConnection : IAsyncDisposable
{
    Task InvokeAsync(IVppRequest request, CancellationToken cancellationToken = default);

    Task<TReply> InvokeAsync<TReply>(IVppRequest<TReply> request, CancellationToken cancellationToken = default)
        where TReply : IVppReply<TReply>;

    IAsyncEnumerable<TDetails> DumpAsync<TDetails>(IVppDump<TDetails> request, CancellationToken cancellationToken = default)
        where TDetails : IVppReply<TDetails>;
}

/// <summary>对应 .api 里的一个 <c>typedef</c>:字段按声明顺序紧排.</summary>
[AttributeUsage(AttributeTargets.Struct)]
public sealed class VppTypeAttribute : Attribute;

/// <summary>
/// 对应 .api 里的一个 <c>define</c>.名字以 <c>_reply</c> / <c>_details</c> 结尾的是回复,其余是请求;
/// 请求的回复不止 retval 时用 <see cref="Reply"/> 指出,一问多答的用 <see cref="Details"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Struct)]
public sealed class VppMessageAttribute(string name, uint crc) : Attribute
{
    public string Name { get; } = name;

    public uint Crc { get; } = crc;

    public Type? Reply { get; init; }

    public Type? Details { get; init; }

    /// <summary>
    /// 回复的头一般是 <c>u16 _vl_msg_id; u32 context;</c>.官方有几条回复在 context 前面还列了 <c>u32 client_index;</c>
    /// (如 <c>sw_interface_rx_placement_details</c>),context 的位置就不一样,要在这里标出来.
    /// </summary>
    public bool ClientIndex { get; init; }
}

/// <summary>定长:<c>string x[n]</c>,或 n 个元素的数组.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class VppFixedAttribute(int length) : Attribute
{
    public int Length { get; } = length;
}

/// <summary>变长数组:元素个数在一个 <paramref name="countSize"/> 字节的字段里,DTO 里不单列.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class VppVectorAttribute(int countSize) : Attribute
{
    public int CountSize { get; } = countSize;

    /// <summary>个数字段不紧挨在数组前面时,它排在哪个字段的前面(写那个字段的名字).</summary>
    public string? Before { get; init; }
}
