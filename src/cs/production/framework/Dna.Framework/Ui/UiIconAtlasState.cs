// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct UiIconAtlasState
{
    public GpuTexture Texture;
    public GpuSampler Sampler;
    public int CellSize;
    public int ColumnCount;
    public int RowCount;
    public int IconCount;
    public int DistanceRange;
}
