// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct UiNeighbors
{
    public uint FirstId;
    public uint LastId;
    public uint BeforeId;
    public uint AfterId;
    public bool IsShown;
}
