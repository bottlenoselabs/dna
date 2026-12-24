// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct Plugin
{
    public const string EntryPoint = "dna_plugin_load";

    internal const string AreCompiledIntoGameSwitch = "bottlenoselabs.Dna.Framework.ArePluginsCompiledIntoGame";

    private const int MaximumReplyBytes = 256;

    private PluginState* _state;

    internal Plugin(PluginState* state)
    {
        _state = state;
    }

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
                return IsRunning && _state->HasInput();
            }
        }
    }

    private readonly bool IsRunning
    {
        get
        {
            unsafe
            {
                return _state != null && _state->IsRunning;
            }
        }
    }

    [FeatureSwitchDefinition(AreCompiledIntoGameSwitch)]
    internal static bool AreCompiledIntoGame => true;

    internal static ReadOnlySpan<byte> EntryPointName => "dna_plugin_load"u8;

    public static bool IsIncluded<TPlugin>()
        where TPlugin : IPlugin
    {
        if (TargetPlatform.IsBrowser)
        {
            return false;
        }

        return AreCompiledIntoGame || PluginLibrary.IsIncluded(TPlugin.LibraryName);
    }

    public static Result<Plugin> Load<TPlugin>()
        where TPlugin : IPlugin
    {
        if (TargetPlatform.IsBrowser)
        {
            return new Error(ErrorCode.NotSupported, "A game in a browser has no plugins: ask Plugin.IsIncluded before loading one."u8);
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
        var result = AreCompiledIntoGame ? PluginFunctions<TPlugin>.Start(ref state) : PluginLibrary.Load(TPlugin.LibraryName, ref state);
        if (result.IsError)
        {
            Memory.Allocator.Free(state.StateBlock);
            Memory.Allocator.Free(block);
            return result.Error;
        }

        state.IsRunning = true;
        unsafe
        {
            return new Plugin((PluginState*)block.Address);
        }
    }

    public static ref TState GetState<TState>()
        where TState : unmanaged, IPluginState
    {
        unsafe
        {
            var state = (TState*)PluginStateAddress<TState>.Value;
            if (state == null)
            {
                Checks.Fail("A plugin's state was asked for before the plugin was loaded, or isn't the one that its StateType says."u8);
            }

            return ref *state;
        }
    }

    public readonly bool HandleEvent(in InputEvent inputEvent)
    {
        unsafe
        {
            return IsRunning && _state->HandleEvent(inputEvent);
        }
    }

    public readonly GpuViewport Show(ref GameClock clock)
    {
        unsafe
        {
            if (_state != null)
            {
                PluginLibrary.SwapWhenBuilt(ref *_state);
            }

            return IsRunning ? _state->Show(ref clock) : Ui.FreeArea;
        }
    }

    public readonly bool BeginWindow(ReadOnlySpan<byte> title)
    {
        unsafe
        {
            return IsRunning && _state->BeginWindow(title);
        }
    }

    public readonly void EndWindow()
    {
        unsafe
        {
            if (IsRunning)
            {
                _state->EndWindow();
            }
        }
    }

    public readonly bool Command(ReadOnlySpan<byte> name)
    {
        return Command(
            name,
            default,
            out _);
    }

    public readonly bool Command(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> parameters,
        out PluginArguments arguments)
    {
        unsafe
        {
            if (!IsRunning)
            {
                arguments = default;
                return false;
            }

            return _state->Command(name, parameters, out arguments);
        }
    }

    public readonly void CommandReply(ReadOnlySpan<byte> utf8)
    {
        unsafe
        {
            if (IsRunning)
            {
                _state->CommandReply(utf8);
            }
        }
    }

    public readonly void CommandReply(ReadOnlySpan<byte> template, in StringFormatValue value)
    {
        Span<byte> reply = stackalloc byte[MaximumReplyBytes];
        CommandReply(Format(reply, template, value));
    }

    public readonly void CommandError(ReadOnlySpan<byte> utf8)
    {
        unsafe
        {
            if (IsRunning)
            {
                _state->CommandError(utf8);
            }
        }
    }

    public readonly void CommandError(ReadOnlySpan<byte> template, in StringFormatValue value)
    {
        Span<byte> reply = stackalloc byte[MaximumReplyBytes];
        CommandError(Format(reply, template, value));
    }

    public void Destroy()
    {
        unsafe
        {
            if (_state == null)
            {
                return;
            }

            if (_state->IsRunning)
            {
                _state->Shutdown();
            }

            Memory.Allocator.Free(_state->StateBlock);
            Memory.Allocator.Free(_state->Block);
        }

        this = default;
    }

    private static ReadOnlySpan<byte> Format(
        Span<byte> destination,
        ReadOnlySpan<byte> template,
        in StringFormatValue value)
    {
        var length = Strings.Format(
            destination,
            template,
            1,
            value,
            default,
            default,
            default,
            out _);
        return destination[..length];
    }
}
