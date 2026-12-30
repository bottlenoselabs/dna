// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct Plugin
{
    public const string EntryPoint = "dna_plugin_load";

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

    internal static ReadOnlySpan<byte> EntryPointName => "dna_plugin_load"u8;

    internal static Result<Plugin> Load(StringSpan name)
    {
        if (TargetPlatform.IsBrowser)
        {
            return new Error(ErrorCode.NotSupported, "A game in a browser has no plugins."u8);
        }

        var created = Create();
        if (created.IsError)
        {
            return created.Error;
        }

        var plugin = created.Value;
        unsafe
        {
            return plugin.Start(PluginLibrary.Load(name, ref *plugin._state));
        }
    }

    internal static Result<Plugin> Load<TPlugin>()
        where TPlugin : IPlugin
    {
        var created = Create();
        if (created.IsError)
        {
            return created.Error;
        }

        var plugin = created.Value;
        unsafe
        {
            return plugin.Start(PluginFunctions<TPlugin>.Start(ref *plugin._state));
        }
    }

    public static ref TState GetSharedState<TState>(StringSpan name)
        where TState : unmanaged, IPluginState
    {
        unsafe
        {
            if (PluginStateAddress<TState>.Value == 0)
            {
                PluginStateAddress<TState>.Set((nint)Memory.GetSharedState<TState>(new StringInline(name), TState.LayoutHash, out _));
            }

            return ref *(TState*)PluginStateAddress<TState>.Value;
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

    public readonly bool HandleEvent(in InputEvent inputEvent, bool isUsed = false)
    {
        unsafe
        {
            return IsRunning && _state->HandleEvent(inputEvent, isUsed);
        }
    }

    public readonly void Update(ref StepClock clock)
    {
        unsafe
        {
            if (IsRunning)
            {
                _state->Update(ref clock);
            }
        }
    }

    public readonly void Show(ref StepClock clock)
    {
        Show(default, ref clock);
    }

    public readonly void Show(Plugin host, ref StepClock clock)
    {
        unsafe
        {
            if (_state != null)
            {
                PluginLibrary.SwapWhenBuilt(ref *_state);
            }

            if (IsRunning)
            {
                _state->Show(this, host, ref clock);
            }
        }
    }

    public readonly bool BeginWindow(StringSpan title)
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

    public readonly bool Command(StringSpan name)
    {
        return Command(
            name,
            default,
            out _);
    }

    public readonly bool Command(
        StringSpan name,
        StringSpan parameters,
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

    public readonly void CommandReply(StringSpan utf8)
    {
        unsafe
        {
            if (IsRunning)
            {
                _state->CommandReply(utf8);
            }
        }
    }

    public readonly void CommandReply(StringSpan template, in StringFormatValue value)
    {
        Span<byte> reply = stackalloc byte[MaximumReplyBytes];
        CommandReply(Format(reply, template, value));
    }

    public readonly void CommandError(StringSpan utf8)
    {
        unsafe
        {
            if (IsRunning)
            {
                _state->CommandError(utf8);
            }
        }
    }

    public readonly void CommandError(StringSpan template, in StringFormatValue value)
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

    private static Result<Plugin> Create()
    {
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
        unsafe
        {
            return new Plugin((PluginState*)block.Address);
        }
    }

    private readonly Result<Plugin> Start(Result result)
    {
        unsafe
        {
            if (result.IsError)
            {
                Memory.Allocator.Free(_state->StateBlock);
                Memory.Allocator.Free(_state->Block);
                return result.Error;
            }

            _state->IsRunning = true;
            return new Plugin(_state);
        }
    }

    private static StringSpan Format(
        Span<byte> destination,
        StringSpan template,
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
