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
            if (_state == null || _state->IsAttached)
            {
                return;
            }

            _state->IsAttached = true;
            if (_state->PluginRegistrySizeBytes != sizeof(MemoryPluginRegistry) || _state->PluginStateSizeBytes != sizeof(PluginState))
            {
                _state->Result = Error.Create(ErrorCode.WrongVersion, "The plugin '{0}' was built with another DNA Framework than the game's: build it with the game."u8, TPlugin.LibraryName);
                return;
            }

            Memory.AttachPluginRegistry(_state->PluginRegistry);
            ref var plugin = ref *_state->Plugin;
            if (plugin.IsRunning)
            {
                plugin.Shutdown();
            }

            _state->Result = PluginFunctions<TPlugin>.Initialize(ref plugin);
            plugin.IsRunning = !_state->Result.IsError;
        }
    }
}
