// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal static class RawFile
{
    public static bool HasChanged(ReadOnlySpan<byte> cookedPath, ulong hash)
    {
        var path = StringDynamic.Create(Memory.Allocator);
        _ = path.Append(cookedPath) && path.Append(".json"u8);
        var file = Files.Open(FileFolder.RawAssets, path.AsUtf8());
        path.Destroy();
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return true;
        }

        var hashNow = FileHash.Create(block.Bytes);
        Memory.Allocator.Free(block);
        return hashNow != hash;
    }
}
