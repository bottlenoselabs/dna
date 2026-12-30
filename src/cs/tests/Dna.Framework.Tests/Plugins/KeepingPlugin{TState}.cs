// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct KeepingPlugin<TState> : IPlugin
    where TState : unmanaged, IPluginState
{
    public static PluginStateType StateType => PluginStateType.Create<TState>();

    public static bool HasInput => false;

    public static string StartsAndStops { get; private set; } = string.Empty;

    public static void Reset()
    {
        StartsAndStops = string.Empty;
    }

    public static void RegisterEntityTypes(EntityRegistry registry)
    {
    }

    public static Result Initialize()
    {
        StartsAndStops += "Start.";
        return Result.Success;
    }

    public static void Shutdown()
    {
        StartsAndStops += "Stop.";
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        return false;
    }

    public static void Update(ref StepClock clock)
    {
    }

    public static GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref StepClock clock)
    {
        return default;
    }

    public static bool BeginWindow(StringSpan title)
    {
        return true;
    }

    public static void EndWindow()
    {
    }

    public static bool Command(
        StringSpan name,
        StringSpan parameters,
        out PluginArguments arguments)
    {
        arguments = default;
        return false;
    }

    public static void CommandReply(StringSpan utf8)
    {
    }

    public static void CommandError(StringSpan utf8)
    {
    }
}
