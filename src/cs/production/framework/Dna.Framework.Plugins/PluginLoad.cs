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
            if (!HasGamesFramework())
            {
                return;
            }

            if (_state->Plugin == null)
            {
                _state->Result = new Error(ErrorCode.NotSupported, "It's a plugin, and the game loaded it as its own library."u8);
                return;
            }

            var registry = EntityRegistry.Current;
            if (ShareRegistry())
            {
                *registry = default;
                TPlugin.RegisterEntityTypes(new EntityRegistry(registry));
            }

            ref var plugin = ref *_state->Plugin;
            _state->Result = PluginFunctions<TPlugin>.Start(ref plugin);
            plugin.IsRunning = !_state->Result.IsError;
        }
    }

    public void AttachGame<TLibrary>()
        where TLibrary : IGameLibrary
    {
        unsafe
        {
            if (!HasGamesFramework())
            {
                return;
            }

            if (ShareRegistry())
            {
                EntityRegistry.Forget();
            }

            if (_state->GameBuild == null)
            {
                _state->Result = new Error(ErrorCode.NotSupported, "It's a game's library, and the game loaded it as a plugin."u8);
                return;
            }

            TLibrary.RegisterEntityTypes(new EntityRegistry(_state->GameBuild));
        }
    }

    private bool HasGamesFramework()
    {
        unsafe
        {
            if (_state == null || _state->LibraryFrameworkHash != 0)
            {
                return false;
            }

            _state->LibraryFrameworkHash = FrameworkBuild.Hash;
            return _state->GameFrameworkHash == FrameworkBuild.Hash;
        }
    }

    private bool ShareRegistry()
    {
        unsafe
        {
            if (Memory.SharedRegistryAddress == _state->SharedRegistry)
            {
                return false;
            }

            Memory.AttachSharedRegistry(_state->SharedRegistry);
            Log.ShareFile();
            Process.AfterCrash = _state->AfterCrash;
            EntityComponents.Forget();
            return true;
        }
    }
}
