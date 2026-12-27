// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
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
        var paths = new byte[assets.Length][];
        var texts = new byte[assets.Length][];
        var pathsBytes = 0;
        var textsBytes = 0;
        for (var i = 0; i < assets.Length; i++)
        {
            paths[i] = Encoding.UTF8.GetBytes(assets[i].Path);
            texts[i] = Encoding.UTF8.GetBytes(assets[i].Text);
            pathsBytes += paths[i].Length;
            textsBytes += texts[i].Length;
        }

        var pathsStart = HeaderBytes + (EntryBytes * assets.Length);
        var textStart = pathsStart + pathsBytes;
        var bundle = new byte[textStart + textsBytes];
        BinaryPrimitives.WriteInt32LittleEndian(bundle, 1);
        BinaryPrimitives.WriteInt32LittleEndian(bundle.AsSpan(4), assets.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bundle.AsSpan(8), pathsBytes);
        var pathStart = 0;
        for (var i = 0; i < assets.Length; i++)
        {
            var entry = bundle.AsSpan(HeaderBytes + (EntryBytes * i));
            BinaryPrimitives.WriteInt64LittleEndian(entry, textStart);
            BinaryPrimitives.WriteInt64LittleEndian(entry[8..], texts[i].Length);
            BinaryPrimitives.WriteInt32LittleEndian(entry[16..], pathStart);
            BinaryPrimitives.WriteInt32LittleEndian(entry[20..], paths[i].Length);
            paths[i].AsSpan().CopyTo(bundle.AsSpan(pathsStart + pathStart));
            texts[i].AsSpan().CopyTo(bundle.AsSpan(textStart));
            pathStart += paths[i].Length;
            textStart += texts[i].Length;
        }

        return bundle;
    }
}
