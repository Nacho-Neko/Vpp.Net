namespace Vpp.Net.Sdk.Memif;

/// <summary>向量化批处理;槽指向 memif 共享内存,批结束须 ReleaseRx.</summary>
public ref struct PacketBatch
{
    private ReadOnlySpan<MemifRxSlot> _slots;

    public PacketBatch(ReadOnlySpan<MemifRxSlot> slots) => _slots = slots;

    public int Count => _slots.Length;

    public PacketBatchEnumerator GetEnumerator() => new(_slots);

    public ref struct PacketBatchEnumerator
    {
        private ReadOnlySpan<MemifRxSlot> _slots;
        private int _index;

        internal PacketBatchEnumerator(ReadOnlySpan<MemifRxSlot> slots)
        {
            _slots = slots;
            _index = -1;
        }

        public MemifRxSlot Current => _slots[_index];
        public bool MoveNext() => ++_index < _slots.Length;
    }
}
