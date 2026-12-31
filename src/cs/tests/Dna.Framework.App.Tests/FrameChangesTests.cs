// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class FrameChangesTests
{
    [Fact]
    public void GivenAChange_WhenTwoFramesHaveNoOther_ThenTheGameIsSettled()
    {
        var changes = default(FrameChanges);
        changes.BeginFrame(1);
        Assert.False(changes.IsSettled);
        changes.BeginFrame(1);
        Assert.False(changes.IsSettled);

        changes.BeginFrame(1);

        Assert.True(changes.IsSettled);
    }

    [Fact]
    public void GivenASettledGame_WhenSomethingChanges_ThenItIsNotSettled()
    {
        var changes = default(FrameChanges);
        changes.BeginFrame(1);
        changes.BeginFrame(1);
        changes.BeginFrame(1);

        changes.BeginFrame(2);

        Assert.False(changes.IsSettled);
    }
}
