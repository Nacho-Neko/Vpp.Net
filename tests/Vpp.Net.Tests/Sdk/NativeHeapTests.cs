using Vpp.Net.Sdk.Native;

namespace Vpp.Net.Tests.Sdk;

public sealed class NativeHeapTests
{
    [Fact]
    public unsafe void Alloc_returns_page_aligned_pointer()
    {
        void* ptr = null;
        try
        {
            ptr = NativeHeap.Alloc(1);
            Assert.True(NativeHeap.IsPageAligned(ptr));
            Assert.True(NativeHeap.SystemPageSize > 0);
        }
        finally
        {
            NativeHeap.Free(ptr);
        }
    }

    [Fact]
    public unsafe void Alloc_rounds_up_to_page_multiple()
    {
        void* a = null;
        void* b = null;
        try
        {
            a = NativeHeap.Alloc(NativeHeap.SystemPageSize - 1);
            b = NativeHeap.Alloc(NativeHeap.SystemPageSize);
            Assert.True(NativeHeap.IsPageAligned(a));
            Assert.True(NativeHeap.IsPageAligned(b));
        }
        finally
        {
            NativeHeap.Free(a);
            NativeHeap.Free(b);
        }
    }

    [Fact]
    public unsafe void PreferHugePages_does_not_throw_when_unavailable()
    {
        void* ptr = null;
        try
        {
            ptr = NativeHeap.Alloc(NativeHeap.SystemHugePageSize, NativeHeapFlags.PreferHugePages);
            Assert.True(NativeHeap.IsPageAligned(ptr));
        }
        finally
        {
            NativeHeap.Free(ptr);
        }
    }
}
