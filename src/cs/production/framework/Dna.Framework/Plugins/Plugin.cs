// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct Plugin
{
    public const string EntryPoint = "dna_plugin_load";

    internal const string AreCompiledIntoGameSwitch = "bottlenoselabs.Dna.Framework.ArePluginsCompiledIntoGame";

    private PluginState* _state;

    private Plugin(PluginState* state)
    {
        _state = state;
    }

    public static bool AreSupported => !TargetPlatform.IsBrowser;

    public readonly bool IsAlive
    {
        get
        {
            unsafe
            {
                return _state != null;
            }
        }
    }

    public readonly bool HasInput
    {
        get
        {
            unsafe
            {
                return _state != null && _state->HasInput();
            }
        }
    }

    [FeatureSwitchDefinition(AreCompiledIntoGameSwitch)]
    internal static bool AreCompiledIntoGame => true;

    internal static ReadOnlySpan<byte> EntryPointName => "dna_plugin_load"u8;

    public static Result<Plugin> Load<TPlugin>()
        where TPlugin : IPlugin
    {
        if (!AreSupported)
        {
            return new Error(ErrorCode.NotSupported, "A game in a browser has no plugins: ask Plugin.AreSupported before loading one."u8);
        }

        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before loading a plugin."u8);
        }

        var block = Memory.Allocator.Allocate<PluginState>(1);
        if (block.IsEmpty)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left to load a plugin."u8);
        }

        ref var state = ref block.GetRef<PluginState>(0);
        state = default;
        state.Block = block;
        var result = AreCompiledIntoGame ? PluginFunctions<TPlugin>.Initialize(ref state) : PluginLibrary.Load(TPlugin.LibraryName, ref state);
        if (result.IsError)
        {
            Memory.Allocator.Free(block);
            return result.Error;
        }

        unsafe
        {
            return new Plugin((PluginState*)block.Address);
        }
    }

    public readonly bool HandleEvent(in InputEvent inputEvent)
    {
        unsafe
        {
            return _state != null && _state->HandleEvent(inputEvent);
        }
    }

    public readonly GpuViewport Show(ref GameClock clock)
    {
        unsafe
        {
            return _state != null ? _state->Show(ref clock) : Ui.FreeArea;
        }
    }

    public readonly bool BeginWindow(ReadOnlySpan<byte> title)
    {
        unsafe
        {
            return _state != null && _state->BeginWindow(title);
        }
    }

    public readonly void EndWindow()
    {
        unsafe
        {
            if (_state != null)
            {
                _state->EndWindow();
            }
        }
    }

    public void Destroy()
    {
        unsafe
        {
            if (_state == null)
            {
                return;
            }

            _state->Shutdown();
            Memory.Allocator.Free(_state->Block);
        }

        this = default;
    }
}
