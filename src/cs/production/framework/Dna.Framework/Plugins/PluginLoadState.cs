// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct PluginLoadState
{
    public nint PluginRegistry;
    public int PluginRegistrySizeBytes;
    public int PluginStateSizeBytes;
    public PluginState* Plugin;
    public Result Result;
    public bool IsAttached;
}
