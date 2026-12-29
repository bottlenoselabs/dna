// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AssetBundleFile
{
    private const int CurrentVersion = 1;

    private FileReader _file;
    private MemoryBlock _bytes;
    private int _assetCount;
    private int _pathsBytes;
    private int _loadedNumber;

    public readonly bool IsOpen => !_bytes.IsEmpty;

    private static int HeaderBytes => Unsafe.SizeOf<AssetBundleHeader>();

    private readonly ReadOnlySpan<AssetBundleEntry> Entries
    {
        get
        {
            unsafe
            {
                return MemoryMarshal.Cast<byte, AssetBundleEntry>(_bytes.Bytes[HeaderBytes..])[.._assetCount];
            }
        }
    }

    private readonly int PathsStart => HeaderBytes + (_assetCount * Unsafe.SizeOf<AssetBundleEntry>());

    private readonly ReadOnlySpan<byte> Paths => _bytes.Bytes.Slice(PathsStart, _pathsBytes);

    public Result Open(in FileReader file)
    {
        var read = ReadStart(file, isWhole: false);
        if (read.IsError)
        {
            Close();
            return read.Error;
        }

        _file = file;
        return Result.Success;
    }

    public Result Load(in FileReader file, int bundleNumber)
    {
        var read = ReadStart(file, isWhole: true);
        if (read.IsError)
        {
            Close();
            return read.Error;
        }

        _loadedNumber = bundleNumber;
        return Result.Success;
    }

    public readonly int ReadLoaded(Span<byte> destination, long offset)
    {
        var rest = _bytes.Bytes[(int)Math.Min(offset, _bytes.Length)..];
        var length = Math.Min(destination.Length, rest.Length);
        rest[..length].CopyTo(destination);
        return length;
    }

    public readonly bool TryFind(ReadOnlySpan<byte> path, out AssetReader asset)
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
                asset = new AssetReader(
                    _file,
                    _loadedNumber,
                    entry.Start,
                    entry.SizeBytes);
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
        _file.Close();
        Memory.Allocator.Free(_bytes);
        this = default;
    }

    private Result ReadStart(in FileReader file, bool isWhole)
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
            return Error.Create(ErrorCode.WrongVersion, "The bundle of assets has version {0}, and this game reads version {1}."u8, header.Version, CurrentVersion);
        }

        var listBytes = HeaderBytes + ((long)header.AssetCount * Unsafe.SizeOf<AssetBundleEntry>()) + header.PathsBytes;
        if (header.AssetCount < 0 || header.PathsBytes < 0 || listBytes > size.Value || listBytes > int.MaxValue)
        {
            return Damaged();
        }

        var bytesToRead = isWhole ? size.Value : listBytes;
        if (bytesToRead > int.MaxValue)
        {
            return Error.Create(ErrorCode.OutOfRange, "A bundle of {0} bytes is bigger than the {1} that can be loaded at once."u8, bytesToRead, int.MaxValue);
        }

        _bytes = Memory.Allocator.Allocate((int)bytesToRead);
        if (_bytes.IsEmpty)
        {
            return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} bytes of a bundle of assets."u8, bytesToRead);
        }

        var bytesRead = file.Read(_bytes.Bytes, 0);
        if (bytesRead.IsError)
        {
            return bytesRead.Error;
        }

        _assetCount = header.AssetCount;
        _pathsBytes = header.PathsBytes;
        return bytesRead.Value == bytesToRead && AreEntriesInside(size.Value) ? Result.Success : Damaged();
    }

    private readonly bool AreEntriesInside(long fileBytes)
    {
        var listBytes = PathsStart + _pathsBytes;
        foreach (ref readonly var entry in Entries)
        {
            var isAssetInside = entry.Start >= listBytes && entry.SizeBytes >= 0 && entry.SizeBytes <= fileBytes - entry.Start;
            var isPathInside = entry.PathStart >= 0 && entry.PathBytes > 0 && entry.PathBytes <= _pathsBytes - entry.PathStart;
            if (!isAssetInside || !isPathInside)
            {
                return false;
            }
        }

        return true;
    }

    private static Error Damaged()
    {
        return new Error(ErrorCode.FileDamaged, "A bundle of the game's assets is damaged. Publish or install the game again."u8);
    }
}
