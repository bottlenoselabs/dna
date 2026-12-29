// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal partial struct FailingPlugin : IPlugin
{
    public static PluginStateType StateType => PluginStateType.Create<FirstBuildState>();

    public static bool HasInput => false;

    public static Result Initialize()
    {
        return new Error(ErrorCode.NotSupported, "This plugin never starts."u8);
    }

    public static void Shutdown()
    {
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        return false;
    }

    public static void Update(ref GameClock clock)
    {
    }

    public static GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref GameClock clock)
    {
        return default;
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
        return false;
    }

    public static void CommandReply(StringSpan utf8)
    {
    }

    public static void CommandError(StringSpan utf8)
    {
    }
}
