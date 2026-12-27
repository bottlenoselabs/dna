// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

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
        var text = StringFixed.Create(Memory.Allocator, 4);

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
        var text = StringFixed.Create(Memory.Allocator, 4);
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
        var text = StringFixed.Create(Memory.Allocator, 8);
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
        _ = Assert.Throws<NullReferenceException>(static () => default(StringFixed).Append("a"u8));
        _ = Assert.Throws<NullReferenceException>(static () => default(StringDynamic).Append("a"u8));

        Assert.All(FailedChecks.Messages, static message => Assert.Contains("was used before it was made", message, StringComparison.Ordinal));
        Assert.NotEmpty(FailedChecks.Messages);
    }

    [Fact]
    public void WhenAStringThatWasNeverMadeIsDestroyed_ThenItIsNotAProblem()
    {
        Assert.False(default(StringFixed).IsAlive);
        Assert.False(default(StringDynamic).IsAlive);

        default(StringFixed).Destroy();
        default(StringDynamic).Destroy();

        Assert.Empty(FailedChecks.Messages);
    }

    private static TestMemory CreateMemory()
    {
        var options = new MemoryOptions
        {
            Size = null,
            GeneralBudget = 64 * Megabyte,
            EntitiesBudget = 16 * Megabyte,
            JobsBudget = 16 * Megabyte,
            FramesBudget = 16 * Megabyte
        };
        return TestMemory.Use(options);
    }
}
