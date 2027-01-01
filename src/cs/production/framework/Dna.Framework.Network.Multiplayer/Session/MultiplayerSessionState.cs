// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MultiplayerSessionState
{
    public MemoryBlock Block;
    public MultiplayerRole Role;
    public MultiplayerRules Rules;
    public MultiplayerHost Host;
    public MultiplayerClient Client;
    public MultiplayerSocket Socket;
    public WorldCopy Confirmed;
    public MultiplayerHeardSounds HeardSounds;
    public SoundQueue Sounds;
}
