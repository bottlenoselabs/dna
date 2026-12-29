// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Games.ArenaOS.Editor;

public partial struct ArenaOSEditorPlugin : IPlugin
{
    private const int MaximumWorldCount = 16;

    public static PluginStateType StateType => PluginStateType.Create<EditorState>();

    public static bool HasInput => false;

    private static ref EditorState State => ref Plugin.GetState<EditorState>();

    [UnmanagedCallersOnly(EntryPoint = Plugin.EntryPoint)]
    public static void Load(PluginLoad load)
    {
        load.Attach<ArenaOSEditorPlugin>();
    }

    public static Result Initialize()
    {
        return Result.Success;
    }

    public static void Shutdown()
    {
        MapEditor.Destroy(ref State.Map);
        State.Saved.Copy.Destroy();
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        isUsed |= State.Camera.HandleEvent(inputEvent, isUsed);
        MapEditor.HandleEvent(ref State.Map, inputEvent, isUsed);
        return isUsed;
    }

    public static void Update(ref GameClock clock)
    {
    }

    public static GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref GameClock clock)
    {
        if (!EditorUi.IsReady || !TryFindWorld(out var world))
        {
            return Ui.FreeArea;
        }

        var gameArea = Ui.FreeArea;
        ref var camera = ref world.Get<Camera>();
        if (host.HasInput)
        {
            camera.Size = CameraView.GetSize(gameArea.Size);
        }

        State.Camera.Update(
            host.HasInput,
            camera,
            gameArea,
            MapFunctions.GetArea(world.Get<Map>()),
            Ui.State.ElapsedTime);
        camera = State.Camera.GetCamera(camera);
        CheatsWindow.Show(host, world);
        ConsoleCommands.Run(
            host,
            world,
            ref State.Saved,
            ref clock);
        EditMap(world, camera, gameArea);
        AnimationEditor.ShowWindow(host, world, ref State.Animation);
        CollisionEditor.ShowWindow(host, world, ref State.Collision);
        MapEditor.ShowWindow(host, world, ref State.Map);
        App.HasUnsavedWork = State.HasRawAssets &&
            (world.Get<Map>().HasUnsavedEdits || AnimationEditor.HasUnsavedEdits(world.Get<AnimationClips>()));
        CollisionEditor.AddOverlay(world, camera, State.Collision);
        MapEditor.AddOverlay(world, State.Map);
        return gameArea;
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

    private static bool TryFindWorld(out World world)
    {
        world = State.World;
        if (world.IsAlive)
        {
            return true;
        }

        Span<World> worlds = stackalloc World[MaximumWorldCount];
        var count = WorldList.Read(worlds);
        for (var i = 0; i < count; i++)
        {
            if (worlds[i].Has<CameraTarget>())
            {
                world = worlds[i];
                Begin(world);
                return true;
            }
        }

        return false;
    }

    private static void Begin(World world)
    {
        State.World = world;
        State.HasRawAssets = Assets.HasRaw();
        MapEditor.Destroy(ref State.Map);
        State.Map = MapEditor.Create(MapFunctions.GetArea(world.Get<Map>()).Minimum, Tiles.Size);
        var size = new Vector2(CharacterFunctions.Width, CharacterFunctions.Height);
        var options = new MapKindOptions
        {
            Box = Aabb.Create(new Vector2(0, size.Y / 2), size / 2)
        };
        MapEditor.AddKind(ref State.Map, MapFunctions.Player, options with { IsOnlyOne = true });
        MapEditor.AddKind(ref State.Map, MapFunctions.Chaser, options);
        MapEditor.AddKind(ref State.Map, MapFunctions.Guard, options);
    }

    private static void EditMap(
        World world,
        Camera camera,
        in GpuViewport gameArea)
    {
        var keptClear = CharacterFunctions.CreateKeptClear(world);
        _ = MapEditor.Edit(
            world,
            ref State.Map,
            camera,
            gameArea,
            keptClear.AsSpan());
        keptClear.Destroy();
    }
}
