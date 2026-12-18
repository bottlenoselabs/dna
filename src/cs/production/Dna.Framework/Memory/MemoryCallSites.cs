// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MemoryCallSites
{
    public const int MaximumCount = 65536;
    public const int MaximumFileLength = 1024;

    private const int FileBytesPerCallSite = 256;

    private MemoryLock _lock;
    private MemoryCallSiteEntry* _entries;
    private int* _entryIndexes;
    private byte* _files;
    private int _filesUsed;
    private int _count;
    private int _capacity;
    private int _entryCapacity;

    public readonly int Capacity => _capacity;

    public static nuint GetSize(int capacity)
    {
        return (nuint)((sizeof(MemoryCallSiteEntry) * GetEntryCapacity(capacity)) + (sizeof(int) * capacity) + GetFileBytesCapacity(capacity));
    }

    public void Initialize(byte* memory, int capacity)
    {
        _capacity = capacity;
        _entryCapacity = GetEntryCapacity(capacity);
        _entries = (MemoryCallSiteEntry*)memory;
        _entryIndexes = (int*)(memory + (sizeof(MemoryCallSiteEntry) * _entryCapacity));
        _files = (byte*)(_entryIndexes + capacity);
        _count = 1;
    }

    public int Get(ReadOnlySpan<byte> file, int line)
    {
        if (_capacity == 0)
        {
            return 0;
        }

        var path = file[..Math.Min(file.Length, MaximumFileLength)];
        var hash = (int)HashMapFunctions.Mix(StringUtf8.GetHash(path) + (ulong)line);
        var id = Find(path, line, hash);
        if (id != 0)
        {
            return id;
        }

        _lock.Enter();
        id = Find(path, line, hash);
        if (id == 0)
        {
            id = Add(path, line, hash);
        }

        _lock.Exit();
        return id;
    }

    public readonly bool TryFind(
        int id,
        out ReadOnlySpan<byte> file,
        out int line)
    {
        unsafe
        {
            if (id <= 0 || id >= Volatile.Read(ref Unsafe.AsRef(in _count)))
            {
                file = default;
                line = 0;
                return false;
            }
        }

        ref var entry = ref GetEntry(GetEntryIndex(id));
        file = GetFileBytes(entry.FileOffset, entry.FileLength);
        line = entry.Line;
        return true;
    }

    private readonly int Find(
        ReadOnlySpan<byte> path,
        int line,
        int hash)
    {
        var mask = _entryCapacity - 1;
        var index = hash & mask;
        while (true)
        {
            ref var entry = ref GetEntry(index);
            if (Volatile.Read(ref entry.IsReady) == 0)
            {
                return 0;
            }

            if (entry.Hash == hash && entry.Line == line && GetFileBytes(entry.FileOffset, entry.FileLength).SequenceEqual(path))
            {
                return entry.Id;
            }

            index = (index + 1) & mask;
        }
    }

    private int Add(
        ReadOnlySpan<byte> path,
        int line,
        int hash)
    {
        if (_count >= _capacity || _filesUsed + path.Length > GetFileBytesCapacity(_capacity))
        {
            return 0;
        }

        var mask = _entryCapacity - 1;
        var index = hash & mask;
        while (GetEntry(index).IsReady != 0)
        {
            index = (index + 1) & mask;
        }

        path.CopyTo(GetFileBytes(_filesUsed, path.Length));
        var id = _count;
        ref var entry = ref GetEntry(index);
        entry.Hash = hash;
        entry.Line = line;
        entry.Id = id;
        entry.FileOffset = _filesUsed;
        entry.FileLength = path.Length;
        _filesUsed += path.Length;
        GetEntryIndex(id) = index;
        Volatile.Write(ref entry.IsReady, 1);
        Volatile.Write(ref _count, id + 1);
        return id;
    }

    private static int GetEntryCapacity(int capacity)
    {
        var entryCapacity = 0;
        if (capacity > 0)
        {
            entryCapacity = 1;
            while (entryCapacity < capacity * 2)
            {
                entryCapacity *= 2;
            }
        }

        return entryCapacity;
    }

    private static int GetFileBytesCapacity(int capacity)
    {
        return capacity * FileBytesPerCallSite;
    }

    private readonly ref MemoryCallSiteEntry GetEntry(int index)
    {
        unsafe
        {
            return ref _entries[index];
        }
    }

    private readonly ref int GetEntryIndex(int id)
    {
        unsafe
        {
            return ref _entryIndexes[id];
        }
    }

    private readonly Span<byte> GetFileBytes(int offset, int length)
    {
        unsafe
        {
            return new Span<byte>(_files + offset, length);
        }
    }
}
