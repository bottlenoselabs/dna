// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct GpuShader
{
    private readonly MemoryBlock _block;
    private readonly int _pathLength;

    private GpuShader(MemoryBlock block, int pathLength)
    {
        _block = block;
        _pathLength = pathLength;
    }

    public ReadOnlySpan<byte> Bytes => _block.IsEmpty ? default : _block.Bytes[_pathLength..];

    internal ReadOnlySpan<byte> Path => _block.IsEmpty ? default : _block.Bytes[.._pathLength];

    public static GpuShader ReadFromFile(ReadOnlySpan<byte> path)
    {
        var file = Files.Open(FileFolder.Assets, path);
        var size = file.GetSize();
        if (size.IsError)
        {
            file.Close();
            return default;
        }

        if (size.Value > int.MaxValue - path.Length)
        {
            file.Close();
            Log.Error("The shader '{0}' is {1} bytes, more than can be read."u8, path, size.Value);
            return default;
        }

        var block = Memory.Allocator.Allocate(path.Length + (int)size.Value);
        if (block.IsEmpty)
        {
            file.Close();
            Log.Error("There's no memory left for the {0} bytes of the shader '{1}'."u8, size.Value, path);
            return default;
        }

        path.CopyTo(block.Bytes);
        var read = file.Read(block.Bytes[path.Length..], 0);
        file.Close();
        if (read.IsError || read.Value != size.Value)
        {
            Memory.Allocator.Free(block);
            Log.Error("The shader '{0}' couldn't be read to its end."u8, path);
            return default;
        }

        return new GpuShader(block, path.Length);
    }

    public static GpuShader FromBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            return default;
        }

        var block = Memory.Allocator.Allocate(bytes.Length);
        if (block.IsEmpty)
        {
            Log.Error("There's no memory left for the {0} bytes of a shader."u8, bytes.Length);
            return default;
        }

        bytes.CopyTo(block.Bytes);
        return new GpuShader(block, 0);
    }

    internal static GpuShader FromBlock(MemoryBlock block)
    {
        return new GpuShader(block, 0);
    }

    public void Destroy()
    {
        if (!_block.IsEmpty)
        {
            Memory.Allocator.Free(_block);
        }
    }
}
