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
    public void AMemoryStringHoldsUtf8()
    {
        using var memory = CreateMemory();
        var text = StringFixed.Create(Memory.Allocator, 64);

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
    public void TextIsInsertedAndRemovedAnywhereInAMemoryString()
    {
        using var memory = CreateMemory();
        var text = StringFixed.Create(Memory.Allocator, 16);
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
    public void AMemoryStringFormatsNumbersWithoutGarbage()
    {
        using var memory = CreateMemory();
        var text = StringFixed.Create(Memory.Allocator, 128);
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
    public void MemoryStringsWithTheSameTextAreEqual()
    {
        using var memory = CreateMemory();
        var first = StringFixed.Create(Memory.Allocator, 16);
        var second = StringFixed.Create(Memory.Allocator, 32);
        _ = first.Append("Level 1"u8);
        _ = second.AppendFormat("Level {0}"u8, 1);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        second.Destroy();
        first.Destroy();
    }

    [Fact]
    public void AStringDynamicGrowsAndKeepsItsText()
    {
        using var memory = CreateMemory();
        var text = StringDynamic.Create(Memory.Allocator, 4);

        Assert.True(text.Append("Héllo"u8));
        Assert.True(text.Append(", "u8));
        Assert.True(text.Append(1234567890L));
        Assert.True(text.AppendFormat(" and {0:0.00}"u8, 0.5f));

        Assert.Equal("Héllo, 1234567890 and 0.50", Utf8Strings.ToString(text));
        Assert.InRange(text.Capacity, text.Length, int.MaxValue);
        text.Clear();
        Assert.True(text.IsEmpty);
        Assert.Equal(string.Empty, Utf8Strings.ToString(text));
        text.Destroy();
    }

    [Fact]
    public void AStringDynamicMakesNoGarbageOnceItHasGrown()
    {
        using var memory = CreateMemory();
        var text = StringDynamic.Create(Memory.Allocator);
        var frame = 0L;
        Format(text, frame, 1.25);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < RepeatCount; i++)
        {
            Format(text, ++frame, 1.25);
        }

        var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        var formatted = Utf8Strings.ToString(text);
        text.Destroy();

        Assert.Equal(0, allocatedBytes);
        Assert.Equal($"Frame {RepeatCount} took 1.250 ms", formatted);
    }

    [Fact]
    public void ATemplateWritesItsValuesInAnyOrderWithTheirFormats()
    {
        using var memory = CreateMemory();
        var text = StringFixed.Create(Memory.Allocator, 64);

        Assert.True(text.AppendFormat("{3}-{2}-{1:0.0}-{0:X2} {{x}}"u8, 255, 1.25, new StringInline("ship"u8), 'z'));

        Assert.Equal("z-ship-1.3-FF {x}", Utf8Strings.ToString(text));
        text.Destroy();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnEmptyStringDynamicGrowsForAValueThatIsLongerThanItsRoom(bool isTemplate)
    {
        using var memory = CreateMemory();
        var value = "A value that is longer than all of the room that a new string has"u8;
        var text = StringDynamic.Create(Memory.Allocator);
        Assert.True(value.Length > text.Capacity);

        Assert.True(isTemplate ? text.AppendFormat("{0}"u8, value) : text.Append(StringFormatValue.FromReadOnlySpan(value)));

        Assert.True(text.AsUtf8().SequenceEqual(value));
        text.Destroy();
    }

    [Fact]
    public void AStringDynamicGrowsForATemplate()
    {
        using var memory = CreateMemory();
        var text = StringDynamic.Create(Memory.Allocator, 4);

        Assert.True(text.AppendFormat("Frame {0} of {1}"u8, 123456789, 987654321));

        Assert.Equal("Frame 123456789 of 987654321", Utf8Strings.ToString(text));
        text.Destroy();
    }

    [Fact]
    public void AStringDynamicCanBeAddedToItselfAsItGrows()
    {
        using var memory = CreateMemory();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Text"u8);
        var text = StringDynamic.Create(allocator, 4);
        Assert.True(text.Append("abcd"u8));

        Assert.True(text.Append(text.AsUtf8()));
        Assert.True(text.Append(text));

        Assert.Equal("abcdabcdabcdabcd", Utf8Strings.ToString(text));
        text.Destroy();
        Assert.Equal(0, allocator.LiveCount);
        allocator.Destroy();
    }

    [Fact]
    public void AStringDynamicCanBeItsOwnTemplateAsItGrows()
    {
        using var memory = CreateMemory();
        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, "Text"u8);
        var text = StringDynamic.Create(allocator, 8);
        Assert.True(text.Append("{0}-{0}."u8));

        Assert.True(text.AppendFormat(text.AsUtf8(), new StringInline("a name of 31 bytes, the longest"u8)));

        Assert.Equal("{0}-{0}.a name of 31 bytes, the longest-a name of 31 bytes, the longest.", Utf8Strings.ToString(text));
        text.Destroy();
        Assert.Equal(0, allocator.LiveCount);
        allocator.Destroy();
    }

    [Fact]
    public void ACopyOfAStringIsTheSameString()
    {
        using var memory = CreateMemory();
        var text = StringFixed.Create(Memory.Allocator, 8);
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
            JobsBudget = 16 * Megabyte,
            FramesBudget = 16 * Megabyte
        };
        return TestMemory.Use(options);
    }

    private static void Format(
        StringFixed text,
        long frame,
        double milliseconds)
    {
        text.Clear();
        _ = text.AppendFormat("Frame {0} took {1:0.000} ms"u8, frame, milliseconds);
    }

    private static void Format(
        StringDynamic text,
        long frame,
        double milliseconds)
    {
        text.Clear();
        _ = text.AppendFormat("Frame {0} took {1:0.000} ms"u8, frame, milliseconds);
    }
}
