// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerPacket
{
    public const uint Format = 0x31_41_4E_44;

    public NetworkAddress To;
    public int Length;
    public MultiplayerPacketBytes Bytes;
}
