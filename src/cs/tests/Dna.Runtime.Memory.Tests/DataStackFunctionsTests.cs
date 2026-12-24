// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed unsafe class DataStackFunctionsTests : IDisposable
{
    public DataStackFunctionsTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void AnArrayGrowsToTheEndOfItsStackAndNoOtherFits()
    {
        var stack = DataStack.Create(Memory.Allocator);
        var array = stack.AddArray(sizeof(byte));
        var largest = DataStackFunctions.ReservedBytes - DataStackState.SizeBytes - DataStackArray.SizeBytes;

        Assert.True(DataStackFunctions.GrowArray(array, largest - 500_000));
        Assert.True(DataStackFunctions.GrowArray(array, largest));
        Assert.False(DataStackFunctions.GrowArray(array, largest + 1));

        Assert.Equal((nint)array->Stack + DataStackFunctions.ReservedBytes, (nint)array->Limit);
        array->Count = (int)largest;
        Assert.True(stack.AddArray(sizeof(byte)) == null);
        Assert.Contains("didn't fit on its DataStack: that gets at most 2048 MB", FailedChecks.Messages[^1], StringComparison.Ordinal);
        stack.Destroy();
    }

    [Fact]
    public void AGenerationIsntANumberThatItemsOftenAre()
    {
        var state = Memory.Allocator.AllocateStack(default);
        var array = DataStackFunctions.AddArray(state, sizeof(int));

        Assert.True(state->Generation > 1_000_000_000);
        Assert.True(array->Generation > 1_000_000_000);
        DataStackFunctions.Destroy(state);
    }
}
