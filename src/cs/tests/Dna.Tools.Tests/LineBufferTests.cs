// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Runtime.Tests;

namespace bottlenoselabs.Dna.Tools.Tests;

public sealed class LineBufferTests : IDisposable
{
    private const int Capacity = 8;

    private LineBuffer _lines;

    public LineBufferTests()
    {
        TestMemory.InitializeShared();
        _lines = LineBuffer.Create(Capacity);
    }

    public void Dispose()
    {
        _lines.Destroy();
        Assert.False(_lines.IsAlive);
    }

    [Fact]
    public void WhenLinesAreAdded_ThenTheyAreTakenInOrder()
    {
        Add("a\nbc\r\n\n");

        Assert.Equal(["a", "bc", string.Empty], TakeLines());
    }

    [Fact]
    public void GivenAPartOfALine_WhenTheRestIsAdded_ThenItIsOneLine()
    {
        Add("a\npau");
        Assert.Equal(["a"], TakeLines());

        Add("se\n");

        Assert.Equal(["pause"], TakeLines());
    }

    [Fact]
    public void WhenALineIsLongerThanTheBuffer_ThenItIsTakenInParts()
    {
        Add("12345678");
        Assert.Equal(["12345678"], TakeLines());

        Add("9\n");

        Assert.Equal(["9"], TakeLines());
    }

    [Fact]
    public void GivenAPartOfALine_WhenTheRestIsTaken_ThenTheBufferIsEmpty()
    {
        Add("a\npau");
        Assert.Equal(["a"], TakeLines());

        var rest = Encoding.UTF8.GetString(_lines.TakeRest().AsUtf8());

        Assert.Equal("pau", rest);
        Assert.True(_lines.TakeRest().IsEmpty);
        Assert.Equal(Capacity, _lines.GetFree().Length);
    }

    [Fact]
    public void GivenTakenLines_WhenThereIsRoomAgain_ThenItIsTheWholeBuffer()
    {
        Add("1234567\n");
        _ = TakeLines();

        Assert.Equal(Capacity, _lines.GetFree().Length);
    }

    [Fact]
    public void GivenADefaultBuffer_WhenItIsUsed_ThenItIsNotAliveAndCanBeDestroyed()
    {
        var lines = default(LineBuffer);

        Assert.False(lines.IsAlive);
        Assert.True(lines.GetFree().IsEmpty);
        Assert.False(lines.TryTakeLine(out _));
        Assert.True(lines.TakeRest().IsEmpty);
        lines.Destroy();
    }

    private void Add(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        bytes.CopyTo(_lines.GetFree());
        _lines.Advance(bytes.Length);
    }

    private List<string> TakeLines()
    {
        var lines = new List<string>();
        while (_lines.TryTakeLine(out var line))
        {
            lines.Add(Encoding.UTF8.GetString(line.AsUtf8()));
        }

        return lines;
    }
}
