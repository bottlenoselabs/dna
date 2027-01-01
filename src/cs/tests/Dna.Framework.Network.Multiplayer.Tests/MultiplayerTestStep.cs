// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class MultiplayerTestStep(in MultiplayerStep step)
{
    private readonly MultiplayerStep _step = step;

    public bool IsPlaying(int player)
    {
        return _step.IsPlaying(player);
    }

    public ReadOnlySpan<byte> GetInput(int player)
    {
        return _step.GetInput(player);
    }
}
