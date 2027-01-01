// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public enum MultiplayerEndReason
{
    None,
    Left,
    NoAnswer,
    LostConnection,
    OtherVersion,
    HostIsFull,
    Desynced,
    TooSlow,
    WorldTooBig,
    WorldUnreadable
}
