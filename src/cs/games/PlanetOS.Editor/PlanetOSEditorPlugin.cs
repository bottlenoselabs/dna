// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Games.PlanetOS.Editor;

public partial struct PlanetOSEditorPlugin : IPlugin
{
    private const int MaximumWorldCount = 16;

    public static ReadOnlySpan<byte> LibraryName => "PlanetOS.Editor"u8;

    public static PluginStateType StateType => default;

    public static bool HasInput => false;

    [UnmanagedCallersOnly(EntryPoint = Plugin.EntryPoint)]
    public static void Load(PluginLoad load)
    {
        load.Attach<PlanetOSEditorPlugin>();
    }

    public static Result Initialize()
    {
        return Result.Success;
    }

    public static void Shutdown()
    {
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        return false;
    }

    public static GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref GameClock clock)
    {
        if (EditorUi.IsReady && TryFindWorld(out var world))
        {
            SolarSystemWindow.Show(host, world);
            ViewWindow.Show(host, ref world.Get<View>());
            HistoryWindow.Show(host, world.Get<History>());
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

    private static bool TryFindWorld(out World world)
    {
        Span<World> worlds = stackalloc World[MaximumWorldCount];
        var count = WorldList.Read(worlds);
        for (var i = 0; i < count; i++)
        {
            if (worlds[i].Has<History>())
            {
                world = worlds[i];
                return true;
            }
        }

        world = default;
        return false;
    }
}
