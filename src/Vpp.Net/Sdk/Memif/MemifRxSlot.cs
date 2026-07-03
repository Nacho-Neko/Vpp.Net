using Vpp.Net.Sdk.Packets;

namespace Vpp.Net.Sdk.Memif;

/// <summary>RX 槽;bytes 指向共享内存,ReleaseRx 前有效.</summary>
public readonly struct MemifRxSlot
{
    private readonly nint _pointer;
    private readonly int _length;

    internal unsafe MemifRxSlot(byte* pointer, int length, int slotIndex)
    {
        _pointer = (nint)pointer;
        _length = length;
        SlotIndex = slotIndex;
    }

    internal int SlotIndex { get; }

    public unsafe ReadOnlySpan<byte> Bytes => new((void*)_pointer, _length);

    public PacketView AsPacketView() => new(Bytes);
}
