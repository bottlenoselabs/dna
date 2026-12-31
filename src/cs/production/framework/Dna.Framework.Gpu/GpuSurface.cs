// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuSurface
{
    private readonly bool _isMade;

    internal GpuSurface(nint handle)
    {
        Handle = handle;
        _isMade = true;
    }

    public bool IsNone => !_isMade;

    internal nint Handle { get; }
}
