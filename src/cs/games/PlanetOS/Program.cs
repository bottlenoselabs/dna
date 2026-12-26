// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Games.PlanetOS;

var gameOptions = new GameOptions
{
    Id = "bottlenoselabs.planetos"u8,
    Version = GameBuild.Version,
    Title = "planetOS"u8,
    Width = 1280,
    Height = 720,
    FrameTimeBudget = TimeSpan.FromSeconds(1.0 / 60),
    Memory = new MemoryOptions
    {
        Size = 192 * MemoryOptions.Megabyte,
        GeneralBudget = 32 * MemoryOptions.Megabyte,
        EntitiesBudget = 16 * MemoryOptions.Megabyte,
        JobsBudget = 2 * MemoryOptions.Megabyte,
        FramesBudget = MemoryOptions.Megabyte,
        GpuBudget = 128 * MemoryOptions.Megabyte
    }
};
return Game.Run<PlanetOSGame>(gameOptions);
