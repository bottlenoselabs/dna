// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct KeepingPlugin<TState> : IPlugin
    where TState : unmanaged, IPluginState
{
    public static PluginStateType StateType => PluginStateType.Create<TState>();

    public static bool HasInput => false;

    public static List<string> StartsAndStops { get; } = [];

    public static void Reset()
    {
        StartsAndStops.Clear();
    }

    public static void RegisterEntityTypes(EntityRegistry registry)
    {
    }

    public static Result Initialize()
    {
        StartsAndStops.Add("Start");
        return Result.Success;
    }

    public static void Shutdown()
    {
        StartsAndStops.Add("Stop");
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        return false;
    }

    public static void Update(ref StepClock clock)
    {
    }

    public static void Show(
        Plugin plugin,
        Plugin host,
        ref StepClock clock)
    {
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
