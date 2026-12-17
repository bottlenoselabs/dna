// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuShader
{
    private readonly MemoryBlock _block;

    private GpuShader(MemoryBlock block)
    {
        _block = block;
    }

    public ReadOnlySpan<byte> Bytes => _block.Bytes;

    public static GpuShader ReadFromFile(ReadOnlySpan<byte> path)
    {
        var file = Files.Open(FileFolder.Game, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError && file.IsOpen)
        {
            Log.Error("The shader '{0}' couldn't be read: {1}"u8, path, read.Error);
        }

        return new GpuShader(block);
    }

    public void Destroy()
    {
        if (!_block.IsEmpty)
        {
            Memory.Allocator.Free(_block);
        }
    }
}
