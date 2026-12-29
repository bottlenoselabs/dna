// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Studio;

var gameOptions = new GameOptions
{
    Id = "bottlenoselabs.dna.studio"u8,
    Version = GameBuild.Version,
    Title = "DNA Studio"u8,
    Width = 560,
    Height = 800
};
return Game.Run<StudioGame>(gameOptions);
