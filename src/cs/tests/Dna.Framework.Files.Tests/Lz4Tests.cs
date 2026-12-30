// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class Lz4Tests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(12, 1)]
    [InlineData(13, 1)]
    [InlineData(300, 1)]
    [InlineData(270, 256)]
    [InlineData(300, 256)]
    [InlineData(65_536, 3)]
    [InlineData(65_536, 256)]
    public void WhenBytesAreCompressed_ThenTheyAreDecompressedToTheSame(int length, int differentBytes)
    {
        var bytes = CreateBytes(length, differentBytes);

        var compressed = Compress(bytes, 0, 0, new int[Lz4.TableLength]);

        var decompressed = new byte[length];
        Assert.True(Lz4.Decompress(compressed, decompressed, 0));
        Assert.Equal(bytes, decompressed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1 << 30)]
    public void WhenABlockRepeatsTheOneBefore_ThenItIsAlmostNothing(int position)
    {
        var block = CreateBytes(1000, 256);
        byte[] both = [.. block, .. block];
        var table = new int[Lz4.TableLength];
        _ = Compress(block, 0, position, table);

        var compressed = Compress(both, block.Length, position, table);

        Assert.InRange(compressed.Length, 1, 50);
        byte[] decompressed = [.. both];
        decompressed.AsSpan(block.Length).Clear();
        Assert.True(Lz4.Decompress(compressed, decompressed, block.Length));
        Assert.Equal(both, decompressed);
    }

    [Fact]
    public void WhenABlockRepeatsBytesThatAreJustTooFarBack_ThenItIsDecompressedToTheSame()
    {
        var bytes = new byte[Lz4.HistoryBytes + 64];
        var repeated = CreateBytes(16, 256);
        repeated.AsSpan().CopyTo(bytes);
        repeated.AsSpan().CopyTo(bytes.AsSpan(Lz4.HistoryBytes));
        var table = new int[Lz4.TableLength];
        _ = Compress(bytes[..Lz4.HistoryBytes], 0, 0, table);

        var compressed = Compress(bytes, Lz4.HistoryBytes, 0, table);

        byte[] decompressed = [.. bytes];
        decompressed.AsSpan(Lz4.HistoryBytes).Clear();
        Assert.True(Lz4.Decompress(compressed, decompressed, Lz4.HistoryBytes));
        Assert.Equal(bytes, decompressed);
    }

    [Fact]
    public void WhenBytesAreCompressed_ThenTheBlockEndsAsTheLz4FormatSays()
    {
        byte[] end = [0x50, 0, 0, 0, 0, 0];

        var few = Compress(new byte[12], 0, 0, new int[Lz4.TableLength]);
        var many = Compress(new byte[300], 0, 0, new int[Lz4.TableLength]);

        Assert.Equal(13, few.Length);
        Assert.Equal(end, many[^6..]);
    }

    [Fact]
    public void GivenALengthThatIsTooLongForANumber_WhenItIsDecompressed_ThenItFails()
    {
        var compressed = new byte[(int.MaxValue / 255) + 16];
        compressed.AsSpan().Fill(255);
        compressed[0] = 0xF0;
        compressed[^1] = 0;

        Assert.False(Lz4.Decompress(compressed, new byte[16], 0));
    }

    [Fact]
    public void GivenABlockInTheLz4Format_WhenItIsDecompressed_ThenItHasItsBytes()
    {
        byte[] compressed = [0x16, (byte)'a', 1, 0, 0x50, .. "bcdef"u8];
        var bytes = new byte[16];

        Assert.True(Lz4.Decompress(compressed, bytes, 0));

        Assert.Equal("aaaaaaaaaaabcdef", Encoding.UTF8.GetString(bytes));
    }

    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 0xF0 })]
    [InlineData(new byte[] { 0xF0, 255, 255 })]
    [InlineData(new byte[] { 0x50, 1, 2 })]
    [InlineData(new byte[] { 0x10, 1 })]
    [InlineData(new byte[] { 0x10, 1, 0, 0, 0x10, 1 })]
    [InlineData(new byte[] { 0x10, 1, 2, 0, 0x10, 1 })]
    [InlineData(new byte[] { 0x1F, 1, 1, 0, 255, 0, 0x10, 1 })]
    public void GivenDamagedBytes_WhenTheyAreDecompressed_ThenItFails(byte[] compressed)
    {
        Assert.False(Lz4.Decompress(compressed, new byte[16], 0));
    }

    [Fact]
    public void WhenAnyByteIsDamaged_ThenDecompressingNeverWritesPastTheEnd()
    {
        var bytes = CreateBytes(300, 3);
        var compressed = Compress(bytes, 0, 0, new int[Lz4.TableLength]);
        var decompressed = new byte[bytes.Length];

        for (var i = 0; i < compressed.Length * 256; i++)
        {
            byte[] damaged = [.. compressed];
            damaged[i / 256] = (byte)i;
            _ = Lz4.Decompress(damaged, decompressed, 0);
        }

        Assert.True(Lz4.Decompress(compressed, decompressed, 0));
    }

    private static byte[] Compress(
        byte[] bytes,
        int historyLength,
        int position,
        int[] table)
    {
        var compressed = new byte[Lz4.GetMostCompressedBytes(bytes.Length - historyLength)];
        var length = Lz4.Compress(
            bytes,
            historyLength,
            position,
            table,
            compressed);
        return compressed[..length];
    }

    private static byte[] CreateBytes(int length, int differentBytes)
    {
        var bytes = new byte[length];
        var number = 1u;
        for (var i = 0; i < length; i++)
        {
            number = (number * 1664525) + 1013904223;
            bytes[i] = (byte)((number >> 24) % (uint)differentBytes);
        }

        return bytes;
    }
}
