// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Examples.Shapes;

var appOptions = new AppOptions
{
    Id = "bottlenoselabs.shapes"u8,
    Version = GameBuild.Version,
    Title = "DNA shapes"u8,
    Width = 1408,
    Height = 768
};
return App.Run<ShapesGame>(appOptions);
