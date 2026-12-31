// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityRecord
{
    public int Table;
    public int Row;
    public uint Generation;
    public int NextFree;
    public int SourceCount;
    public bool IsDying;
    public bool IsChangeWaiting;
}
