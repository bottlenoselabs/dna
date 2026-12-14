// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed unsafe class AppleThreadTests
{
    private static int _threadId;

    [Fact]
    public void AFunctionRunsOnAThreadOfItsOwn()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "These are macOS's threads.");

        Assert.True(AppleThread.Start(&SetThreadId, out var thread));
        AppleThread.Join(thread);

        Assert.NotEqual(0, _threadId);
        Assert.NotEqual(Environment.CurrentManagedThreadId, _threadId);
        Assert.False(AppleThread.IsMain);
    }

    private static void SetThreadId()
    {
        _threadId = Environment.CurrentManagedThreadId;
    }
}
