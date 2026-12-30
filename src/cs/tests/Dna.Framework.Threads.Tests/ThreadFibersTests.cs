// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class ThreadFibersTests : IDisposable
{
    public ThreadFibersTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void WhenAFiberIsCreatedOnAStackThatIsTooSmall_ThenItIsAProblemAndThereIsNone()
    {
        nint fiber;
        unsafe
        {
            fiber = ThreadFibers.Create(new byte[ThreadFibers.SmallestStackBytes - 1], null);
        }

        Assert.Equal(0, fiber);
        Assert.Contains("too small", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }
}
