// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct AssetReader
{
    private readonly FileReader _file;
    private readonly long _start;
    private readonly long _sizeBytes;
    private readonly int _loadedBundleNumber;
    private readonly bool _isInBundle;

    internal AssetReader(FileReader file)
    {
        _file = file;
    }

    internal AssetReader(
        FileReader bundle,
        int loadedBundleNumber,
        long start,
        long sizeBytes)
    {
        _file = bundle;
        _loadedBundleNumber = loadedBundleNumber;
        _start = start;
        _sizeBytes = sizeBytes;
        _isInBundle = true;
    }

    public bool IsOpen => _isInBundle || _file.IsOpen;

    internal bool IsInLoadedBundle => _isInBundle && _loadedBundleNumber != 0;

    public Result<long> GetSize()
    {
        return _isInBundle ? new Result<long>(_sizeBytes) : _file.GetSize();
    }

    public Result<int> Read(Span<byte> destination, long offset)
    {
        if (!_isInBundle)
        {
            return _file.Read(destination, offset);
        }

        if (offset < 0)
        {
            return Error.Create(ErrorCode.OutOfRange, "An asset can't be read from before its start, at {0}."u8, offset);
        }

        var restBytes = Math.Max(_sizeBytes - offset, 0);
        var wanted = destination[..(int)Math.Min(destination.Length, restBytes)];
        if (wanted.IsEmpty)
        {
            return new Result<int>(0);
        }

        return _loadedBundleNumber == 0
            ? _file.Read(wanted, _start + offset)
            : Assets.ReadLoadedBundle(_loadedBundleNumber, wanted, _start + offset);
    }

    public Result ReadAll(MemoryAllocator allocator, out MemoryBlock block)
    {
        if (!_isInBundle)
        {
            return _file.ReadAll(allocator, out block);
        }

        block = default;
        if (_sizeBytes > int.MaxValue)
        {
            return Error.Create(ErrorCode.FileUnreadable, "An asset of {0} bytes is bigger than the {1} that can be read at once."u8, _sizeBytes, int.MaxValue);
        }

        if (_sizeBytes == 0)
        {
            return Result.Success;
        }

        block = allocator.Allocate((int)_sizeBytes);
        if (block.IsEmpty)
        {
            return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} bytes of an asset."u8, _sizeBytes);
        }

        var read = Read(block.Bytes, 0);
        if (read.IsError || read.Value != block.Length)
        {
            allocator.Free(block);
            block = default;
            return new Error(ErrorCode.FileUnreadable, "An asset couldn't be read to its end."u8);
        }

        return Result.Success;
    }

    public void Close()
    {
        if (!_isInBundle)
        {
            _file.Close();
        }
    }
}
