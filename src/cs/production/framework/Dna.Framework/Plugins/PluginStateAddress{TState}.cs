// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class PluginStateAddress<TState>
    where TState : unmanaged, IPluginState
{
    public static nint Value { get; private set; }

    public static void Set(nint address)
    {
        Value = address;
    }
}
