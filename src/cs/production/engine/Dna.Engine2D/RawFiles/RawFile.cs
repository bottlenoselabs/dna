// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal static class RawFile
{
    public static bool HasChanged(ReadOnlySpan<byte> cookedPath, ulong hash)
    {
        var extension = ".json"u8;
        var path = Memory.LocalStack.CreateStringBounded(cookedPath.Length + extension.Length);
        _ = path.Append(cookedPath) && path.Append(extension);
        var file = Assets.OpenRaw(path.AsUtf8());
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
