// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct GpuTextureState
{
    public ulong Image;
    public ulong Memory;
    public ulong View;
    public ulong WritableView;
    public uint SwapchainImage;
    public int AcquireNumber;
}
