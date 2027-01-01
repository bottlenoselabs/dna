// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Examples.Inputs;

var appOptions = new AppOptions
{
    Id = "bottlenoselabs.inputs"u8,
    Version = GameBuild.Version,
    Title = "DNA inputs"u8,
    Width = 1280,
    Height = 720
};
return App.Run<InputsGame>(appOptions);
