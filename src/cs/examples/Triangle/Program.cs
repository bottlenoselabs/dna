// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Examples.Triangle;

var gameOptions = new GameOptions
{
    Id = "bottlenoselabs.triangle"u8,
    Version = GameBuild.Version,
    Title = "DNA triangle"u8,
    Width = 512,
    Height = 512
};
return Game.Run<TriangleGame>(gameOptions);
