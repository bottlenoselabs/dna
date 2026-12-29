// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Games.PlanetOS;

var appOptions = new AppOptions
{
    Id = "bottlenoselabs.planetos"u8,
    Version = GameBuild.Version,
    Title = "planetOS"u8,
    Width = 1280,
    Height = 720,
    FrameTimeBudget = TimeSpan.FromSeconds(1.0 / 60),
    Memory = new MemoryOptions
    {
        Size = 208 * MemoryOptions.Megabyte,
        GeneralBudget = 32 * MemoryOptions.Megabyte,
        EntitiesBudget = 16 * MemoryOptions.Megabyte,
        JobsBudget = 2 * MemoryOptions.Megabyte,
        GpuBudget = 152 * MemoryOptions.Megabyte
    }
};
return App.Run<PlanetOSGame>(appOptions);
