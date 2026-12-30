// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class StringCheckTests : IDisposable
{
    private const long Megabyte = MemoryOptions.Megabyte;

    public StringCheckTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void GivenAMemoryStringWithTooLittleRoom_WhenTextIsAppended_ThenItKeepsOnlyWholeCharacters()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 4);

        var isWhole = text.Append("abcé"u8);

        Assert.False(isWhole);
        Assert.Equal("abc", Utf8Strings.ToString(text));
        Assert.Contains("is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        text.Destroy();
    }

    [Fact]
    public void GivenAMemoryStringWithTooLittleRoom_WhenTextIsInserted_ThenItIsAProblemAndItStaysAsItWas()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 4);
        _ = text.Append("abc"u8);

        var isInserted = text.Insert(1, "é"u8);

        Assert.False(isInserted);
        Assert.Equal("abc", Utf8Strings.ToString(text));
        Assert.Contains("is full", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        text.Destroy();
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(4, 0)]
    [InlineData(0, 4)]
    [InlineData(2, -1)]
    public void WhenTextIsInsertedOrRemovedOutsideAMemoryString_ThenItIsAProblemAndItStaysAsItWas(int index, int length)
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 8);
        _ = text.Append("abc"u8);

        if (length == 0)
        {
            Assert.False(text.Insert(index, "x"u8));
        }
        else
        {
            text.Remove(index, length);
        }

        Assert.Equal("abc", Utf8Strings.ToString(text));
        Assert.Single(FailedChecks.Messages);
        text.Destroy();
    }

    [Fact]
    public void WhenAStringThatWasNeverMadeIsUsed_ThenItIsAProblem()
    {
        Assert.False(default(StringBounded).Append("a"u8));
        Assert.True(default(StringBounded).AsUtf8().IsEmpty);
        Assert.False(default(StringBuilder).Append("a"u8));
        Assert.False(default(StringBuilder).Append(1));
        Assert.True(default(StringBuilder).AsUtf8().IsEmpty);

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("was used before it was made", message, StringComparison.Ordinal));
        Assert.NotEmpty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenAStringThatWasNeverMadeIsDestroyed_ThenItIsNotAProblem()
    {
        Assert.False(default(StringBounded).IsAlive);
        Assert.False(default(StringBuilder).IsAlive);

        default(StringBounded).Destroy();
        default(StringBuilder).Destroy();

        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenADestroyedString_WhenItIsUsed_ThenItIsAProblem()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 8);
        _ = text.Append("abc"u8);
        text.Destroy();

        Assert.False(text.IsAlive);
        Assert.False(text.Append("a"u8));
        Assert.False(text.Append(1));
        Assert.False(text.AppendFormat("{0}"u8, 1));
        Assert.False(text.Insert(0, "a"u8));
        Assert.True(text.AsUtf8().IsEmpty);
        Assert.Equal(0, text.Length);
        text.Remove(0, 0);
        text.Clear();

        Assert.Equal(8, FailedChecks.Count("after it was destroyed"));
        Assert.Equal(8, FailedChecks.Messages.Count);
    }

    [Fact]
    public void GivenADestroyedString_WhenItIsDestroyedAgain_ThenItIsAProblem()
    {
        using var memory = CreateMemory();
        var text = StringBounded.Create(Memory.Allocator, 8);
        text.Destroy();

        text.Destroy();

        Assert.Contains("after it was destroyed", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void WhenAStringIsMadeWithACapacityThatItCannotHave_ThenItIsAProblemAndItIsNotAlive(int capacity)
    {
        using var memory = CreateMemory();
        var stack = MemoryStack.Create(Memory.Allocator);

        Assert.False(StringBounded.Create(Memory.Allocator, capacity).IsAlive);
        Assert.False(stack.CreateStringBounded(capacity).IsAlive);

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("A StringBounded was asked for a capacity", message, StringComparison.Ordinal));
        Assert.Equal(2, FailedChecks.Messages.Count);
        stack.Destroy();
    }

    private static TestMemory CreateMemory()
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 64 * Megabyte,
            EntitiesBudget = 16 * Megabyte,
            JobsBudget = 16 * Megabyte
        };
        return TestMemory.Use(options);
    }
}
