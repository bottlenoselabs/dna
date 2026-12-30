// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class StringBuilderTests : IDisposable
{
    private const int MaximumStackBytes = 1 << 16;
    private const int LongTextBytes = 50_000;

    private readonly TestMemory _memory;
    private readonly MemoryStack _stack;

    public StringBuilderTests()
    {
        FailedChecks.Capture();
        _memory = TestMemory.Use(new MemoryOptions { MaximumStackBytes = MaximumStackBytes });
        _stack = MemoryStack.Create(Memory.Allocator);
    }

    public void Dispose()
    {
        _stack.Destroy();
        _memory.Dispose();
        FailedChecks.Release();
    }

    [Fact]
    public void WhenTextAndValuesAreAppended_ThenItHasThemInOrder()
    {
        var text = _stack.CreateStringBuilder();
        Assert.True(text.IsEmpty);

        Assert.True(text.Append("Héllo"u8));
        Assert.True(text.Append(", "u8));
        Assert.True(text.Append(42));
        Assert.True(text.Append(0.5f, "0.00"u8));

        Assert.Equal("Héllo, 420.50", Utf8Strings.ToString(text.AsUtf8()));
        Assert.Equal(14, text.Length);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenABuilder_WhenItIsTakenAsAStringSpan_ThenItHasOnlyItsText()
    {
        var builder = _stack.CreateStringBuilder();
        _ = builder.Append("Ship"u8);

        StringSpan text = builder;

        Assert.True(text == "Ship"u8);
    }

    [Fact]
    public void GivenABuilder_WhenItIsAppendedToAString_ThenItsTextIsAtTheEnd()
    {
        var text = _stack.CreateStringBounded(16);
        var builder = _stack.CreateStringBuilder();
        _ = text.Append("My "u8);
        _ = builder.Append("Ship"u8);

        Assert.True(text.Append(builder));

        Assert.Equal("My Ship", Utf8Strings.ToString(text));
    }

    [Fact]
    public void WhenMoreIsAppendedThanAPageHolds_ThenItGrowsAndKeepsItsText()
    {
        var text = _stack.CreateStringBuilder();
        var expected = new System.Text.StringBuilder();

        for (var i = 0; expected.Length < LongTextBytes; i++)
        {
            Assert.True(text.Append(i));
            Assert.True(text.Append(", "u8));
            _ = expected.Append(i).Append(", ");
        }

        Assert.Equal(expected.ToString(), System.Text.Encoding.UTF8.GetString(text.AsUtf8()));
    }

    [Fact]
    public void WhenALongTextIsAppendedAByteAtATime_ThenItHasAllOfIt()
    {
        var added = CreateLongText();
        var text = _stack.CreateStringBuilder();

        for (var i = 0; i < added.Length; i++)
        {
            _ = text.Append(added.AsSpan(i, 1));
        }

        Assert.True(text.AsUtf8().SequenceEqual(added));
    }

    [Fact]
    public void WhenManyValuesWithAFormatAreAppended_ThenEachHasItsFormat()
    {
        const int count = 10_000;
        var text = _stack.CreateStringBuilder();

        for (var i = 0; i < count; i++)
        {
            _ = text.Append(0.5f, "0.00"u8);
        }

        Assert.Equal(4 * count, text.Length);
        for (var i = 0; i < count; i++)
        {
            Assert.True(text.AsUtf8().Slice(4 * i, 4).SequenceEqual("0.50"u8));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAnEmptyBuilder_WhenALongTextIsAppended_ThenItHasAllOfIt(bool isValue)
    {
        var added = CreateLongText();
        var text = _stack.CreateStringBuilder();

        Assert.True(Append(text, added, isValue));

        Assert.True(text.AsUtf8().SequenceEqual(added));
    }

    [Fact]
    public void WhenItIsAppendedToItself_ThenItHasItsTextAgain()
    {
        var text = _stack.CreateStringBuilder();
        _ = text.Append(CreateLongText().AsSpan(0, LongTextBytes / 2));

        Assert.True(text.Append(text.AsUtf8()));

        var half = LongTextBytes / 2;
        Assert.Equal(LongTextBytes, text.Length);
        Assert.True(text.AsUtf8()[..half].SequenceEqual(text.AsUtf8()[half..]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenMoreIsAppendedThanItsStackCanHold_ThenItIsAProblemAndItKeepsItsText(bool isValue)
    {
        var text = _stack.CreateStringBuilder();
        _ = text.Append("abc"u8);
        var tooLong = new byte[MaximumStackBytes];

        Assert.False(Append(text, tooLong, isValue));

        Assert.Equal("abc", Utf8Strings.ToString(text.AsUtf8()));
        Assert.Contains("A StringBuilder couldn't grow", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnotherAboveIt_WhenThatIsFilled_ThenEachHasItsOwnText()
    {
        var added = CreateLongText().AsSpan(0, LongTextBytes / 4);
        var lower = _stack.CreateStringBuilder();
        _ = lower.Append("lower"u8);
        var upper = _stack.CreateStringBuilder();

        Assert.True(upper.Append(added));

        Assert.Equal("lower", Utf8Strings.ToString(lower.AsUtf8()));
        Assert.True(upper.AsUtf8().SequenceEqual(added));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAnArrayAboveIt_WhenTextIsAppended_ThenItIsAProblemAndNothingIsAdded(bool isValue)
    {
        var text = _stack.CreateStringBuilder();
        _ = text.Append("abc"u8);
        _ = _stack.CreateArrayBounded<int>(1);

        Assert.False(Append(text, "d"u8, isValue));

        Assert.Equal("abc", Utf8Strings.ToString(text.AsUtf8()));
        Assert.Contains("while something was above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAnArrayThatWasAboveIt_WhenTextIsAppended_ThenItGrowsAgain()
    {
        var added = CreateLongText();
        var text = _stack.CreateStringBuilder();
        _stack.CreateArrayBounded<int>(1).Destroy();

        Assert.True(text.Append(added));

        Assert.True(text.AsUtf8().SequenceEqual(added));
    }

    [Fact]
    public void GivenAnArrayAboveIt_WhenItIsDestroyed_ThenItIsAProblemAndItStays()
    {
        var text = _stack.CreateStringBuilder();
        _ = _stack.CreateArrayBounded<int>(1);

        text.Destroy();

        Assert.True(text.IsAlive);
        Assert.Contains("destroyed before what is above it", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenADestroyedBuilder_WhenItIsUsed_ThenItIsAProblem()
    {
        var text = _stack.CreateStringBuilder();
        text.Destroy();
        var next = _stack.CreateStringBuilder();
        _ = next.Append("next"u8);

        Assert.False(text.IsAlive);
        Assert.False(text.Append("a"u8));
        Assert.False(text.Append(1));
        Assert.True(text.AsUtf8().IsEmpty);
        text.Destroy();

        Assert.Equal("next", Utf8Strings.ToString(next.AsUtf8()));
        Assert.Equal(4, FailedChecks.Count("after it was destroyed"));
        Assert.Equal(4, FailedChecks.Messages.Count);
    }

    [Fact]
    public void GivenATextThatWasBuilt_WhenItIsBuiltAgain_ThenItTakesNoMoreMemoryAndNoGarbageIsMade()
    {
        var added = CreateLongText();
        Build(_stack, added);
        var allocatedBytes = Memory.Allocator.AllocatedBytes;
        var garbageBytes = GC.GetAllocatedBytesForCurrentThread();

        Build(_stack, added);

        Assert.Equal(garbageBytes, GC.GetAllocatedBytesForCurrentThread());
        Assert.Equal(allocatedBytes, Memory.Allocator.AllocatedBytes);
    }

    [Fact]
    public void GivenTwoTextsThatWereBuiltAboveEachOther_WhenTheyAreBuiltAgain_ThenTheyTakeNoMoreMemory()
    {
        BuildTwo(_stack);
        var allocatedBytes = Memory.Allocator.AllocatedBytes;

        BuildTwo(_stack);

        Assert.Equal(allocatedBytes, Memory.Allocator.AllocatedBytes);
    }

    private static void Build(MemoryStack stack, byte[] added)
    {
        var text = stack.CreateStringBuilder();
        _ = text.Append(added);
        text.Destroy();
    }

    private static void BuildTwo(MemoryStack stack)
    {
        var lower = stack.CreateStringBuilder();
        _ = lower.Append("lower"u8);
        var upper = stack.CreateStringBuilder();
        _ = upper.Append("upper"u8);
        upper.Destroy();
        lower.Destroy();
    }

    private static bool Append(
        StringBuilder text,
        ReadOnlySpan<byte> added,
        bool isValue)
    {
        return isValue ? text.Append(StringFormatValue.FromReadOnlySpan(added)) : text.Append(added);
    }

    private static byte[] CreateLongText()
    {
        var text = new byte[LongTextBytes];
        for (var i = 0; i < text.Length; i++)
        {
            text[i] = (byte)('a' + (i % 26));
        }

        return text;
    }
}
