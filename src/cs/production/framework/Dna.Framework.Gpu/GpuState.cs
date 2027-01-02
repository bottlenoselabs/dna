// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GpuState
{
    public PoolBounded<GpuTextureState> Textures;
    public GpuTimesState Times;
    public long RecordingCount;
    public bool IsWithoutGpu;
    public bool IsFrameMemoryFullLogged;
}
