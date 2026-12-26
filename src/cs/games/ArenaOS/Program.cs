// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Games.ArenaOS;

var gameOptions = new GameOptions
{
    Id = "bottlenoselabs.arenaos"u8,
    Version = GameBuild.Version,
    Title = "arenaOS"u8,
    Width = 1280,
    Height = 720,
    FrameTimeBudget = TimeSpan.FromSeconds(1.0 / 60),
    Memory = new MemoryOptions
    {
        Size = 192 * MemoryOptions.Megabyte,
        GeneralBudget = 24 * MemoryOptions.Megabyte,
        EntitiesBudget = 8 * MemoryOptions.Megabyte,
        JobsBudget = 2 * MemoryOptions.Megabyte,
        FramesBudget = MemoryOptions.Megabyte,
        GpuBudget = 128 * MemoryOptions.Megabyte
    }
};
return Game.Run<ArenaOSGame>(gameOptions);
