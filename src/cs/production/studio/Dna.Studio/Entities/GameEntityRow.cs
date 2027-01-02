// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameEntityRow
{
    public int Slot;
    public uint Generation;
    public int ComponentCount;
    public bool IsAlive;
    public bool CanDestroy;
}
