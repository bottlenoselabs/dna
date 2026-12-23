// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal struct AssetBundle
{
    private const int CurrentVersion = 1;

    private FileReader _file;
    private MemoryBlock _list;
    private int _assetCount;

    public readonly bool IsOpen => _file.IsOpen;

    private static int HeaderBytes => Unsafe.SizeOf<AssetBundleHeader>();

    private readonly ReadOnlySpan<AssetBundleEntry> Entries
    {
        get
        {
            unsafe
            {
                return MemoryMarshal.Cast<byte, AssetBundleEntry>(_list.Bytes[HeaderBytes..])[.._assetCount];
            }
        }
    }

    private readonly ReadOnlySpan<byte> Paths => _list.Bytes[(HeaderBytes + (_assetCount * Unsafe.SizeOf<AssetBundleEntry>()))..];

    public Result Open(in FileReader file)
    {
        var read = ReadList(file);
        if (read.IsError)
        {
            if (!_list.IsEmpty)
            {
                Memory.Allocator.Free(_list);
            }

            this = default;
            return read.Error;
        }

        _file = file;
        return Result.Success;
    }

    public readonly bool TryFind(ReadOnlySpan<byte> path, out FileReader asset)
    {
        var entries = Entries;
        var paths = Paths;
        var first = 0;
        var end = entries.Length;
        while (first < end)
        {
            var middle = first + ((end - first) / 2);
            ref readonly var entry = ref entries[middle];
            var order = path.SequenceCompareTo(paths.Slice(entry.PathStart, entry.PathBytes));
            if (order == 0)
            {
                asset = _file.GetPart(entry.Start, entry.SizeBytes);
                return true;
            }

            if (order < 0)
            {
                end = middle;
            }
            else
            {
                first = middle + 1;
            }
        }

        asset = default;
        return false;
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        _file.Close();
        Memory.Allocator.Free(_list);
        this = default;
    }

    private Result ReadList(in FileReader file)
    {
        var size = file.GetSize();
        if (size.IsError)
        {
            return size.Error;
        }

        Span<byte> headerBytes = stackalloc byte[HeaderBytes];
        var headerRead = file.Read(headerBytes, 0);
        if (headerRead.IsError)
        {
            return headerRead.Error;
        }

        if (headerRead.Value != HeaderBytes)
        {
            return Damaged();
        }

        AssetBundleHeader header;
        unsafe
        {
            header = MemoryMarshal.Read<AssetBundleHeader>(headerBytes);
        }

        if (header.Version != CurrentVersion)
        {
            return Error.Create(ErrorCode.WrongVersion, "The bundle of the game's assets has version {0}, and this game reads version {1}."u8, header.Version, CurrentVersion);
        }

        var listBytes = HeaderBytes + ((long)header.AssetCount * Unsafe.SizeOf<AssetBundleEntry>()) + header.PathsBytes;
        if (header.AssetCount < 0 || header.PathsBytes < 0 || listBytes > size.Value || listBytes > int.MaxValue)
        {
            return Damaged();
        }

        _list = Memory.Allocator.Allocate((int)listBytes);
        if (_list.IsEmpty)
        {
            return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} bytes of the list of the game's assets."u8, listBytes);
        }

        var listRead = file.Read(_list.Bytes, 0);
        if (listRead.IsError)
        {
            return listRead.Error;
        }

        _assetCount = header.AssetCount;
        return listRead.Value == listBytes && AreEntriesInside(size.Value) ? Result.Success : Damaged();
    }

    private readonly bool AreEntriesInside(long fileBytes)
    {
        var pathsBytes = Paths.Length;
        foreach (ref readonly var entry in Entries)
        {
            var isAssetInside = entry.Start >= _list.Length && entry.SizeBytes >= 0 && entry.SizeBytes <= fileBytes - entry.Start;
            var isPathInside = entry.PathStart >= 0 && entry.PathBytes > 0 && entry.PathBytes <= pathsBytes - entry.PathStart;
            if (!isAssetInside || !isPathInside)
            {
                return false;
            }
        }

        return true;
    }

    private static Error Damaged()
    {
        return new Error(ErrorCode.FileDamaged, "The bundle of the game's assets is damaged. Publish or install the game again."u8);
    }
}
