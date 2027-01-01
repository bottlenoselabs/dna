// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal partial struct SameSizeBuildState : IPluginState, IBuildState
{
    private ulong _bits;

    public long Value
    {
        readonly get => (long)_bits;
        set => _bits = (ulong)value;
    }
}
