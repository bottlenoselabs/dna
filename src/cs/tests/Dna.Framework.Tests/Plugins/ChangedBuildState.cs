// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal partial struct ChangedBuildState : IPluginState, IBuildState
{
    public long Value { get; set; }

    public bool IsNew { get; set; }
}
