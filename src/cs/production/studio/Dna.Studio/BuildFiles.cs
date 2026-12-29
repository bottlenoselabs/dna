// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class BuildFiles
{
    public static StringSpan Games => "Games.txt"u8;

    public static StringSpan BuildAssetyardCommand => "BuildAssetyard.txt"u8;

    public static StringSpan CookCommand => "CookGame.txt"u8;

    public static StringSpan BuildCommand => "BuildGame.txt"u8;

    public static StringSpan StudioFolder => "StudioFolder.txt"u8;

    public static MemoryBlock Read(StringSpan path)
    {
        var file = Files.Open(FileFolder.Game, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            Log.Error("{0} couldn't be read, so DNA Studio can't build or cook: {1}"u8, path, read.Error);
        }

        return block;
    }
}
