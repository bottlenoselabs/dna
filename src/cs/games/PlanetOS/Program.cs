// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Games.PlanetOS;

var gameOptions = new GameOptions
{
    Title = "planetOS"u8,
    Width = 1280,
    Height = 720,
    FrameTimeBudget = TimeSpan.FromSeconds(1.0 / 60)
};
return Game.Run<PlanetOSGame>(gameOptions);
