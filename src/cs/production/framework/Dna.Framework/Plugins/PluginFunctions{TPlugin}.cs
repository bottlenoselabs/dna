// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class PluginFunctions<TPlugin>
    where TPlugin : IPlugin
{
    public static Result Initialize(ref PluginState plugin)
    {
        unsafe
        {
            plugin.Shutdown = &Shutdown;
            plugin.HasInput = &HasInput;
            plugin.HandleEvent = &HandleEvent;
            plugin.Show = &Show;
            plugin.BeginWindow = &BeginWindow;
            plugin.EndWindow = &EndWindow;
            plugin.Command = &Command;
            plugin.CommandReply = &CommandReply;
            plugin.CommandError = &CommandError;
        }

        return TPlugin.Initialize();
    }

    private static void Shutdown()
    {
        TPlugin.Shutdown();
    }

    private static bool HasInput()
    {
        return TPlugin.HasInput;
    }

    private static bool HandleEvent(in InputEvent inputEvent)
    {
        return TPlugin.HandleEvent(inputEvent);
    }

    private static GpuViewport Show(ref GameClock clock)
    {
        return TPlugin.Show(ref clock);
    }

    private static bool BeginWindow(ReadOnlySpan<byte> title)
    {
        return TPlugin.BeginWindow(title);
    }

    private static void EndWindow()
    {
        TPlugin.EndWindow();
    }

    private static bool Command(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> parameters,
        out PluginArguments arguments)
    {
        return TPlugin.Command(
            name,
            parameters,
            out arguments);
    }

    private static void CommandReply(ReadOnlySpan<byte> utf8)
    {
        TPlugin.CommandReply(utf8);
    }

    private static void CommandError(ReadOnlySpan<byte> utf8)
    {
        TPlugin.CommandError(utf8);
    }
}
