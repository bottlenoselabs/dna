// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct PluginLoadState
{
    public ulong GameFrameworkHash;
    public ulong LibraryFrameworkHash;
    public nint SharedRegistry;
    public PluginState* Plugin;
    public Result Result;
    public ArrayDynamic<SystemState> GameSystems;
    public ArrayDynamic<EntityTypeLayout> GameLayouts;
}
