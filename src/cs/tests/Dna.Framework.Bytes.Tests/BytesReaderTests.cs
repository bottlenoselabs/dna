// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class BytesReaderTests
{
    [Fact]
    public void WhenValuesAreRead_ThenTheyComeInOrderAndTheRestIsLeft()
    {
        var reader = new BytesReader([7, 0x34, 0x12, 1, 2, 3, 4]);

        var first = reader.Read<byte>();
        var second = reader.Read<ushort>();
        var third = reader.Read(2);

        Assert.Equal(7, first);
        Assert.Equal(0x1234, second);
        Assert.True(third.SequenceEqual((ReadOnlySpan<byte>)[1, 2]));
        Assert.True(reader.Rest.SequenceEqual((ReadOnlySpan<byte>)[3, 4]));
        Assert.False(reader.IsPastEnd);
    }

    [Fact]
    public void WhenEveryByteIsRead_ThenTheReaderIsNotPastTheEnd()
    {
        var reader = new BytesReader([1, 2]);

        var read = reader.Read(2);

        Assert.True(read.SequenceEqual((ReadOnlySpan<byte>)[1, 2]));
        Assert.Equal(0, reader.Rest.Length);
        Assert.False(reader.IsPastEnd);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(-1)]
    [InlineData(long.MaxValue)]
    [InlineData(long.MinValue)]
    [InlineData(0x1_0000_0001)]
    public void WhenALengthDoesNotFit_ThenNothingIsReadAndTheReaderIsPastTheEnd(long length)
    {
        var reader = new BytesReader([1, 2]);

        var readCount = reader.Read(length).Length;

        Assert.Equal(0, readCount);
        Assert.Equal(0, reader.Rest.Length);
        Assert.True(reader.IsPastEnd);
    }

    [Fact]
    public void WhenAValueIsCutShort_ThenItIsZeroAndTheReaderIsPastTheEnd()
    {
        var reader = new BytesReader([1, 2, 3]);

        var value = reader.Read<uint>();

        Assert.Equal(0u, value);
        Assert.True(reader.IsPastEnd);
    }

    [Fact]
    public void GivenAReaderPastTheEnd_WhenMoreIsRead_ThenItStaysPastTheEnd()
    {
        var reader = new BytesReader([1, 2]);
        _ = reader.Read(3);

        var value = reader.Read<byte>();
        var number = reader.ReadNumber();
        var emptyCount = reader.Read(0).Length;

        Assert.Equal(0, value);
        Assert.Equal(0ul, number);
        Assert.Equal(0, emptyCount);
        Assert.True(reader.IsPastEnd);
    }

    [Theory]
    [InlineData(new byte[] { 0 }, 0ul)]
    [InlineData(new byte[] { 0x7F }, 127ul)]
    [InlineData(new byte[] { 0x80, 0x01 }, 128ul)]
    [InlineData(new byte[] { 0xAC, 0x02 }, 300ul)]
    [InlineData(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x01 }, ulong.MaxValue)]
    public void WhenANumberIsRead_ThenItHasSevenBitsOfEachByte(byte[] bytes, ulong expected)
    {
        var reader = new BytesReader(bytes);

        var number = reader.ReadNumber();

        Assert.Equal(expected, number);
        Assert.Equal(0, reader.Rest.Length);
        Assert.False(reader.IsPastEnd);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(100)]
    public void GivenANumberThatNeverEnds_WhenItIsRead_ThenItIsZeroAndTheReaderIsPastTheEnd(int byteCount)
    {
        var bytes = new byte[byteCount];
        bytes.AsSpan().Fill(0xFF);
        var reader = new BytesReader(bytes);

        var number = reader.ReadNumber();

        Assert.Equal(0ul, number);
        Assert.True(reader.IsPastEnd);
    }
}
