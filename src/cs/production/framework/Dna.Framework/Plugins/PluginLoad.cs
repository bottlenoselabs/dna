// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct PluginLoad
{
    private readonly PluginLoadState* _state;

    internal PluginLoad(PluginLoadState* state)
    {
        _state = state;
    }

    public void Attach<TPlugin>()
        where TPlugin : IPlugin
    {
        unsafe
        {
            if (_state == null || _state->LibraryFrameworkHash != 0)
            {
                return;
            }

            _state->LibraryFrameworkHash = FrameworkBuild.Hash;
            if (_state->GameFrameworkHash != FrameworkBuild.Hash)
            {
                return;
            }

            if (Memory.SharedRegistryAddress != _state->SharedRegistry)
            {
                Memory.AttachSharedRegistry(_state->SharedRegistry);
                EntityComponents.Forget();
                TPlugin.RegisterEntityTypes();
            }

            ref var plugin = ref *_state->Plugin;
            _state->Result = PluginFunctions<TPlugin>.Start(ref plugin);
            plugin.IsRunning = !_state->Result.IsError;
        }
    }
}
