// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Games.ArenaOS;

var gameOptions = new GameOptions
{
    Title = "arenaOS"u8,
    Width = 1280,
    Height = 720,
    FrameTimeBudget = TimeSpan.FromSeconds(1.0 / 60)
};
return Game.Run<ArenaOSGame>(gameOptions);
