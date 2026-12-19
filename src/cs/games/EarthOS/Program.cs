// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Games.EarthOS;

var gameOptions = new GameOptions
{
    Title = "earthOS"u8,
    Width = 1280,
    Height = 720
};
return Game.Run<EarthOSGame>(gameOptions);
