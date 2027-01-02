// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    [Fact]
    public void GivenAMultisampledBatch_WhenOneShapeForEachPipelineIsDrawn_ThenAllOfThemAreDrawn()
    {
        InitializeOrSkip(new ShapeBatchOptions { IsMultisampled = true });
        AddOneForEachPipeline(Size / 2f);

        var pixels = DrawAndRead();

        Assert.Equal(7, CountDrawnFromTheLeft(pixels));
        Assert.Empty(LogMessages.Messages);
    }
}
