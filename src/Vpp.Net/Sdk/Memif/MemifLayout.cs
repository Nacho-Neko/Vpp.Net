using System.Runtime.InteropServices;

namespace Vpp.Net.Sdk.Memif;

/// <summary>
/// memif 共享内存 ABI 布局(对齐 VPP extras/libmemif/src/memif.h):
/// ring 头 128B(cookie@0/flags@4/head@6/tail@64),descriptor 16B 自 128 起.
/// </summary>
internal static unsafe class MemifLayout
{
    public static int RingBytes(int ringEntries)
        => MemifConstants.RingHeaderBytes + ringEntries * MemifConstants.DescriptorBytes;

    public static int Log2RingSize(int ringEntries)
    {
        var log2 = 0;
        var size = 1;
        while (size < ringEntries)
        {
            size <<= 1;
            log2++;
        }

        if (size != ringEntries)
            throw new ArgumentException($"ring entries must be power of two, got {ringEntries}", nameof(ringEntries));
        return log2;
    }

    public static long RegionBytes(int ringEntries, int bufferSize)
    {
        var rings = (long)RingBytes(ringEntries) * 2;
        var buffers = (long)bufferSize * ringEntries * 2;
        return rings + buffers;
    }

    public static void InitRing(byte* ringPtr, ushort flags)
    {
        var ring = (MemifRingHeader*)ringPtr;
        ring->Cookie = MemifConstants.Cookie;
        ring->Flags = flags;
        ring->Head = 0;
        ring->Tail = 0;
    }

    public static MemifDescriptor* Descriptor(byte* ringPtr, int index)
        => (MemifDescriptor*)(ringPtr + MemifConstants.RingHeaderBytes + index * MemifConstants.DescriptorBytes);
}

/// <summary>memif_ring_t 头(cacheline 对齐:head 与 tail 分属不同 cacheline).</summary>
[StructLayout(LayoutKind.Explicit, Size = MemifConstants.RingHeaderBytes)]
internal struct MemifRingHeader
{
    [FieldOffset(0)] public uint Cookie;
    [FieldOffset(4)] public ushort Flags;
    [FieldOffset(6)] public ushort Head;
    [FieldOffset(64)] public ushort Tail;
}

/// <summary>memif_desc_t(packed,16B).</summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct MemifDescriptor
{
    public ushort Flags;
    public ushort Region;
    public uint Length;
    public uint Offset;
    public uint Metadata;
}
