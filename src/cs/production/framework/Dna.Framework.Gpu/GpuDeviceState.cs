// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GpuDeviceState
{
    public ObjectPoolBounded<GpuTextureState> Textures;
    public GpuTimesState Times;
    public bool IsWithoutGpu;
    public bool IsFrameMemoryFullLogged;
}
