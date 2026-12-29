// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class PluginFunctions<TPlugin>
    where TPlugin : IPlugin
{
    public static Result Start(ref PluginState plugin)
    {
        var stateType = TPlugin.StateType;
        if (plugin.IsRunning && HasStateOf(plugin, stateType))
        {
            stateType.SetAddress(GetStateAddress(plugin));
            Fill(ref plugin);
            return Result.Success;
        }

        if (plugin.IsRunning)
        {
            unsafe
            {
                plugin.Shutdown();
            }
        }

        Memory.Allocator.Free(plugin.StateBlock);
        plugin.StateBlock = default;
        plugin.IsRunning = false;
        if (stateType.SizeBytes > 0)
        {
            plugin.StateBlock = Memory.Allocator.Allocate(stateType.SizeBytes);
            if (plugin.StateBlock.IsEmpty)
            {
                return Error.Create(ErrorCode.OutOfMemory, "There's no memory left for the {0} bytes of a plugin's state."u8, stateType.SizeBytes);
            }

            plugin.StateBlock.Bytes.Clear();
        }

        plugin.StateLayoutHash = stateType.LayoutHash;
        stateType.SetAddress(GetStateAddress(plugin));
        Fill(ref plugin);
        var result = TPlugin.Initialize();
        if (result.IsError)
        {
            stateType.SetAddress(0);
            return result.Error;
        }

        return Result.Success;
    }

    private static bool HasStateOf(in PluginState plugin, in PluginStateType stateType)
    {
        return stateType.SizeBytes > 0 && plugin.StateBlock.Length == stateType.SizeBytes && plugin.StateLayoutHash == stateType.LayoutHash;
    }

    private static nint GetStateAddress(in PluginState plugin)
    {
        unsafe
        {
            return (nint)plugin.StateBlock.Address;
        }
    }

    private static void Fill(ref PluginState plugin)
    {
        unsafe
        {
            plugin.Shutdown = &Shutdown;
            plugin.HasInput = &HasInput;
            plugin.HandleEvent = &HandleEvent;
            plugin.Update = &Update;
            plugin.Show = &Show;
            plugin.BeginWindow = &BeginWindow;
            plugin.EndWindow = &EndWindow;
            plugin.Command = &Command;
            plugin.CommandReply = &CommandReply;
            plugin.CommandError = &CommandError;
        }
    }

    private static void Shutdown()
    {
        TPlugin.Shutdown();
        TPlugin.StateType.SetAddress(0);
    }

    private static bool HasInput()
    {
        return TPlugin.HasInput;
    }

    private static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        return TPlugin.HandleEvent(inputEvent, isUsed);
    }

    private static void Update(ref GameClock clock)
    {
        TPlugin.Update(ref clock);
    }

    private static GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref GameClock clock)
    {
        return TPlugin.Show(plugin, host, ref clock);
    }

    private static bool BeginWindow(StringSpan title)
    {
        return TPlugin.BeginWindow(title);
    }

    private static void EndWindow()
    {
        TPlugin.EndWindow();
    }

    private static bool Command(
        StringSpan name,
        StringSpan parameters,
        out PluginArguments arguments)
    {
        return TPlugin.Command(
            name,
            parameters,
            out arguments);
    }

    private static void CommandReply(StringSpan utf8)
    {
        TPlugin.CommandReply(utf8);
    }

    private static void CommandError(StringSpan utf8)
    {
        TPlugin.CommandError(utf8);
    }
}
