// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Examples.Sprite;

var gameOptions = new GameOptions
{
    Title = "DNA sprite"u8,
    Width = 640,
    Height = 480
};
return Game.Run<SpriteGame>(gameOptions);
