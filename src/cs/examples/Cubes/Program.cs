// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Examples.Cubes;

var gameOptions = new GameOptions
{
    Title = "DNA cubes"u8,
    Width = 960,
    Height = 640
};
return Game.Run<CubesGame>(gameOptions);
