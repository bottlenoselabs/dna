// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct WorldBytesHeader
{
    public const ulong DnaWorld = 0x31_44_4C_52_57_41_4E_44;

    public ulong Format;
    public ulong Hash;
    public long ProgressCount;
    public int TypeCount;
    public int SystemCount;
    public int SingletonCount;
    public int RecordCount;
    public int TableCount;
    public int FreeCount;
}
