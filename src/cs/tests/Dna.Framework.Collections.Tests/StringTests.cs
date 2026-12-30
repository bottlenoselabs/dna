// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Memory))]
[CollectionDefinition(nameof(Memory), DisableParallelization = true)]
public sealed class StringTests
{
    private const long Megabyte = MemoryOptions.Megabyte;
    private const int RepeatCount = 1000;

    [Fact]
    public void WhenTextAndNumbersAreAppendedToAMemoryString_ThenItHasThemAsUtf8()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 64);

        Assert.True(text.Append("Héllo"u8));
        Assert.True(text.Append(", "u8));
        Assert.True(text.Append(42));
        Assert.True(text.Append(0.5f, "0.00"u8));

        Assert.Equal("Héllo, 420.50", Utf8Strings.ToString(text));
        Assert.Equal(14, text.Length);
        Assert.Equal(64, text.Capacity);
        text.Clear();
        Assert.True(text.IsEmpty);
        text.Destroy();
    }

    [Fact]
    public void GivenAMemoryString_WhenTextThatJustFitsIsInserted_ThenItIsFull()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 4);
        _ = text.Append("ad"u8);

        Assert.True(text.Insert(1, "bc"u8));

        Assert.Equal("abcd", Utf8Strings.ToString(text));
        text.Destroy();
    }

    [Fact]
    public void GivenAMemoryString_WhenTextIsInsertedAndRemovedAnywhere_ThenTheRestStays()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 16);
        _ = text.Append("Hllo"u8);

        Assert.True(text.Insert(1, "é"u8));
        Assert.Equal("Héllo", Utf8Strings.ToString(text));
        Assert.True(text.Insert(0, "> "u8));
        Assert.True(text.Insert(text.Length, "!"u8));
        Assert.Equal("> Héllo!", Utf8Strings.ToString(text));
        text.Remove(3, 2);
        text.Remove(0, 2);
        text.Remove(text.Length - 1, 1);

        Assert.Equal("Hllo", Utf8Strings.ToString(text));
        text.Destroy();
    }

    [Fact]
    public void GivenAMemoryStringThatWasUsed_WhenNumbersAreFormatted_ThenNoGarbageIsMade()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 128);
        var frame = 0L;
        var milliseconds = 1.25;
        Format(text, frame, milliseconds);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < RepeatCount; i++)
        {
            Format(text, ++frame, milliseconds);
        }

        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        var formatted = Utf8Strings.ToString(text);
        text.Destroy();

        Assert.Equal(0, allocatedBytes);
        Assert.Equal($"Frame {RepeatCount} took 1.250 ms", formatted);
    }

    [Fact]
    public void GivenMemoryStringsWithTheSameText_WhenTheyAreCompared_ThenTheyAreEqual()
    {
        using var memory = CreateMemory();
        var first = StringBounded.Create(Memory.Allocator, 16);
        var second = StringBounded.Create(Memory.Allocator, 32);
        _ = first.Append("Level 1"u8);
        _ = second.AppendFormat("Level {0}"u8, 1);

        Assert.Equal(first, second);
        second.Destroy();
        first.Destroy();
    }

    [Fact]
    public void GivenAStringWithRoom_WhenItIsTakenAsAStringSpan_ThenItHasOnlyItsText()
    {
        using var memory = CreateMemory();
        var name = StringBounded.Create(Memory.Allocator, 16);
        _ = name.Append("Ship"u8);

        StringSpan text = name;

        Assert.True(text == "Ship"u8);
        name.Destroy();
    }

    [Fact]
    public void GivenTwoStringsOnAStack_WhenEachIsFilled_ThenEachHasItsOwnText()
    {
        using var memory = CreateMemory();
        var stack = MemoryStack.Create(Memory.Allocator);
        var first = stack.CreateStringBounded(5);
        var second = stack.CreateStringBounded(5);

        Assert.True(first.Append("first"u8));
        Assert.True(second.Append("other"u8));

        Assert.Equal("first", Utf8Strings.ToString(first));
        Assert.Equal("other", Utf8Strings.ToString(second));
        second.Destroy();
        first.Destroy();
        stack.Destroy();
    }

    [Fact]
    public void GivenAStringOnAStack_WhenItIsDestroyed_ThenItIsNotAlive()
    {
        using var memory = CreateMemory();
        var stack = MemoryStack.Create(Memory.Allocator);
        var text = stack.CreateStringBounded(5);

        text.Destroy();

        Assert.False(text.IsAlive);
        stack.Destroy();
    }

    [Fact]
    public void WhenATemplateHasItsValuesInAnyOrder_ThenTheyAreWrittenThereWithTheirFormats()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 64);

        Assert.True(text.AppendFormat("{3}-{2}-{1:0.0}-{0:X2} {{x}}"u8, 255, 1.25, new StringInline("ship"u8), 'z'));

        Assert.Equal("z-ship-1.3-FF {x}", Utf8Strings.ToString(text));
        text.Destroy();
    }

    [Fact]
    public void GivenACopyOfAString_WhenTextIsAppendedToIt_ThenTheStringHasItToo()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 8);
        var copy = text;

        Assert.True(copy.Append("12345678"u8));

        Assert.Equal(8, text.Capacity);
        Assert.Equal("12345678", Utf8Strings.ToString(text));
        text.Destroy();
    }

    private static TestMemory CreateMemory()
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 64 * Megabyte,
            EntitiesBudget = 64 * Megabyte,
            JobsBudget = 16 * Megabyte
        };
        return TestMemory.Use(options);
    }

    private static void Format(
        StringBounded text,
        long frame,
        double milliseconds)
    {
        text.Clear();
        _ = text.AppendFormat("Frame {0} took {1:0.000} ms"u8, frame, milliseconds);
    }
}
