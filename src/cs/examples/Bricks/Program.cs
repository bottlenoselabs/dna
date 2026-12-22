// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Examples.Bricks;

var gameOptions = new GameOptions
{
    Title = "DNA bricks"u8,
    Width = 960,
    Height = 720
};
return Game.Run<BricksGame>(gameOptions);
