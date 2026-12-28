// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS.Editor;

internal struct SavedArena
{
    public WorldCopy Copy;
    public GameClock Clock;
    public int MapEditCount;
    public int MapReloadCount;
}
