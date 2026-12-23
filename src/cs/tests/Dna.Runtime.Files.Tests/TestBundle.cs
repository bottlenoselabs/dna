// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

internal static class TestBundle
{
    public const int HeaderBytes = 16;
    public const int EntryBytes = 24;

    public static string ReadAsset(ReadOnlySpan<byte> path)
    {
        var asset = Files.Open(FileFolder.Assets, path);
        var read = asset.ReadAll(Memory.Allocator, out var block);
        asset.Close();
        Assert.False(read.IsError);
        var text = Encoding.UTF8.GetString(block.Bytes);
        if (!block.IsEmpty)
        {
            Memory.Allocator.Free(block);
        }

        return text;
    }

    public static byte[] Create(params (string Path, string Text)[] assets)
    {
        var paths = assets.Select(asset => Encoding.UTF8.GetBytes(asset.Path)).ToArray();
        var texts = assets.Select(asset => Encoding.UTF8.GetBytes(asset.Text)).ToArray();
        var pathsBytes = paths.Sum(path => path.Length);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(1);
        writer.Write(assets.Length);
        writer.Write(pathsBytes);
        writer.Write(0);
        var pathStart = 0;
        var start = (long)HeaderBytes + (EntryBytes * assets.Length) + pathsBytes;
        for (var i = 0; i < assets.Length; i++)
        {
            writer.Write(start);
            writer.Write((long)texts[i].Length);
            writer.Write(pathStart);
            writer.Write(paths[i].Length);
            start += texts[i].Length;
            pathStart += paths[i].Length;
        }

        foreach (var bytes in paths.Concat(texts))
        {
            writer.Write(bytes);
        }

        return stream.ToArray();
    }
}
