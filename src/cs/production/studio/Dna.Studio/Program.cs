// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Studio;

const int GeneralMegabytes = 512;

var appOptions = new AppOptions
{
    Id = "bottlenoselabs.dna.studio"u8,
    Version = GameBuild.Version,
    Title = "DNA Studio"u8,
    Width = 1280,
    Height = 800,
    Memory = new MemoryOptions { GeneralBudget = GeneralMegabytes * MemoryOptions.Megabyte }
};
return App.Run<StudioGame>(appOptions);
