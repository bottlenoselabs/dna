// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameWorldSummary
{
    public int WorldIndex;
    public int SystemCount;
    public int SingletonCount;
    public int TableCount;
    public int EntityCount;
    public int NameOffset;
    public int NameLength;
    public bool IsClient;
}
