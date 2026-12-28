// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Editor.Assistant;

public partial struct AssistantPlugin : IPlugin
{
    public static PluginStateType StateType => PluginStateType.Create<AssistantState>();

    public static bool HasInput => false;

    private static ref AssistantState State => ref Plugin.GetState<AssistantState>();

    [UnmanagedCallersOnly(EntryPoint = Plugin.EntryPoint)]
    public static void Load(PluginLoad load)
    {
        load.Attach<AssistantPlugin>();
    }

    public static Result Initialize()
    {
        State.Chat = Chat.Create();
        if (!State.Chat.IsAlive)
        {
            Shutdown();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the Assistant."u8);
        }

        return Result.Success;
    }

    public static void Shutdown()
    {
        State.Chat.Destroy();
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        return isUsed;
    }

    public static GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref GameClock clock)
    {
        ChatFunctions.ReadAnswer(ref State.Chat);
        if (EditorUi.IsReady && host.BeginWindow("Assistant"u8))
        {
            ChatWindow.Show(ref State.Chat);
            host.EndWindow();
        }

        return Ui.FreeArea;
    }

    public static bool BeginWindow(ReadOnlySpan<byte> title)
    {
        return false;
    }

    public static void EndWindow()
    {
    }

    public static bool Command(
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> parameters,
        out PluginArguments arguments)
    {
        arguments = default;
        return false;
    }

    public static void CommandReply(ReadOnlySpan<byte> utf8)
    {
    }

    public static void CommandError(ReadOnlySpan<byte> utf8)
    {
    }
}
