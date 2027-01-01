// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct MemorySnapshotBlockReader
{
    private const int LinesCapacity = 64 * 1024;
    private const int MaximumAllocatorSlotCount = 64 * 1024;
    private const long GenerationOfBlocks = -1;

    private FileReader _file;
    private LineBuffer _lines;
    private MemoryBlock _isSlotCounted;
    private long _offset;

    public bool IsWhole { get; private set; }

    public static MemorySnapshotBlockReader Create(StringSpan path)
    {
        return new MemorySnapshotBlockReader
        {
            _file = File.Open(FileFolder.System, path),
            _lines = LineBuffer.Create(LinesCapacity),
            _isSlotCounted = Memory.Allocator.Allocate(MaximumAllocatorSlotCount)
        };
    }

    public bool TryRead(out MemorySnapshotBlock block)
    {
        block = default;
        if (!_lines.IsAlive || _isSlotCounted.IsEmpty)
        {
            return false;
        }

        while (TryTakeLine(out var line))
        {
            var fields = line.AsUtf8();
            var kind = GameMetricsFunctions.TakeField(ref fields);
            if (kind.SequenceEqual("end"u8))
            {
                IsWhole = true;
                return false;
            }

            var isRead = true;
            var isCounted = false;
            if (kind.SequenceEqual("block"u8))
            {
                isRead = TryReadBlock(fields, ref block, out isCounted);
            }
            else if (kind.SequenceEqual("stack"u8))
            {
                isRead = TryReadStack(fields, ref block, out isCounted);
            }
            else if (kind.SequenceEqual("allocator"u8))
            {
                isRead = TryReadAllocator(fields);
            }

            if (!isRead || isCounted)
            {
                return isRead;
            }
        }

        return false;
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_isSlotCounted);
        _lines.Destroy();
        _file.Close();
        this = default;
    }

    private bool TryTakeLine(out StringSpan line)
    {
        while (!_lines.TryTakeLine(out line))
        {
            var read = _file.Read(_lines.GetFree(), _offset);
            if (read.IsError || read.Value == 0)
            {
                return false;
            }

            _lines.Advance(read.Value);
            _offset += read.Value;
        }

        return true;
    }

    private readonly bool TryReadAllocator(ReadOnlySpan<byte> line)
    {
        var fields = line;
        if (!TryReadSlot(ref fields, out var slot))
        {
            return false;
        }

        _ = GameMetricsFunctions.TakeField(ref fields);
        _isSlotCounted.Bytes[slot] = GameMetricsFunctions.TakeField(ref fields).SequenceEqual(MemorySnapshotFileFunctions.NoSource) ? (byte)1 : (byte)0;
        return true;
    }

    private readonly bool TryReadBlock(
        ReadOnlySpan<byte> line,
        ref MemorySnapshotBlock block,
        out bool isCounted)
    {
        var fields = line;
        var isIdRead = GameMetricsFunctions.TryReadLong(GameMetricsFunctions.TakeField(ref fields), out var id);
        block.Key = new MemorySnapshotBlockKey(id, GenerationOfBlocks);
        return TryReadMemory(fields, ref block, out isCounted) && isIdRead;
    }

    private readonly bool TryReadStack(
        ReadOnlySpan<byte> line,
        ref MemorySnapshotBlock block,
        out bool isCounted)
    {
        var fields = line;
        var name = GameMetricsFunctions.TakeField(ref fields);
        var split = Math.Max(name.IndexOf((byte)'-'), 0);
        var isIdRead = GameMetricsFunctions.TryReadLong(name[..split], out var id);
        var isGenerationRead = GameMetricsFunctions.TryReadLong(name[Math.Min(split + 1, name.Length)..], out var generation);
        block.Key = new MemorySnapshotBlockKey(id, generation);
        return TryReadMemory(fields, ref block, out isCounted) && isIdRead && isGenerationRead;
    }

    private readonly bool TryReadMemory(
        ReadOnlySpan<byte> line,
        ref MemorySnapshotBlock block,
        out bool isCounted)
    {
        var fields = line;
        var isSlotRead = TryReadSlot(ref fields, out var slot);
        isCounted = isSlotRead && _isSlotCounted.Bytes[slot] != 0;
        return GameMetricsFunctions.TryReadLong(GameMetricsFunctions.TakeField(ref fields), out block.Size) && isSlotRead && block.Size >= 0;
    }

    private static bool TryReadSlot(scoped ref ReadOnlySpan<byte> fields, out int slot)
    {
        var isRead = GameMetricsFunctions.TryReadLong(GameMetricsFunctions.TakeField(ref fields), out var number);
        slot = isRead && number is >= 0 and < MaximumAllocatorSlotCount ? (int)number : -1;
        return slot >= 0;
    }
}
