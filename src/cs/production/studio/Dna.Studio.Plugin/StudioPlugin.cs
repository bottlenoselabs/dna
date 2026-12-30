// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Studio.Plugin;

public partial struct StudioPlugin : IPlugin
{
    public static PluginStateType StateType => PluginStateType.Create<StudioPluginState>();

    public static bool HasInput => false;

    [UnmanagedCallersOnly(EntryPoint = Dna.Framework.Plugin.EntryPoint)]
    public static void Load(PluginLoad load)
    {
        load.Attach<StudioPlugin>();
    }

    public static Result Initialize()
    {
        ref var state = ref Dna.Framework.Plugin.GetState<StudioPluginState>();
        state.IsReady = true;
        return Result.Success;
    }

    public static void Shutdown()
    {
        ref var state = ref Dna.Framework.Plugin.GetState<StudioPluginState>();
        state.IsReady = false;
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        return false;
    }

    public static void Update(ref StepClock clock)
    {
    }

    public static void Show(
        Dna.Framework.Plugin plugin,
        Dna.Framework.Plugin host,
        ref StepClock clock)
    {
    }

    public static bool BeginWindow(StringSpan title)
    {
        return false;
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
        if (name == "perf"u8)
        {
            StudioMetrics.Send();
            return true;
        }

        if (name == "perf on"u8)
        {
            Profiler.Start();
            StudioMetrics.Send();
            return true;
        }

        if (name == "perf off"u8)
        {
            Profiler.Stop();
            StudioMetrics.Send();
            return true;
        }

        return StudioEntities.TryHandle(name);
    }

    public static void CommandReply(StringSpan utf8)
    {
    }

    public static void CommandError(StringSpan utf8)
    {
    }
}
