// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS.Editor;

internal static class ArenaWindow
{
    private const int StormStep = 10;

    public static void Show(Plugin editor, World world)
    {
        if (!editor.BeginWindow("Arena"u8))
        {
            return;
        }

        EditorUi.Text("{0} bullets"u8, BulletFunctions.Query(world).Count);
        ref var storm = ref world.Get<BulletStorm>();
        _ = EditorUi.Checkbox("Bullet storm"u8, ref storm.IsOn);
        EditorUi.Tooltip("Keeps the arena filled with bullets"u8);
        var stormOptions = new EditorUiNumberScrubberOptions
        {
            Step = StormStep,
            Maximum = BulletFunctions.MostInAStorm
        };
        _ = EditorUi.NumberScrubber(
            "Storm size"u8,
            ref storm.Count,
            stormOptions);
        var player = world.Get<CameraTarget>().Entity;
        if (player.IsAlive)
        {
            ShowPlayer(player);
        }

        EditorUi.Text("{0} characters"u8, CharacterFunctions.Query(world).Count);
        _ = EditorUi.Checkbox("Crowd"u8, ref world.Get<Crowd>().IsOn);
        EditorUi.Tooltip("Fills the arena with 64 characters"u8);
        editor.EndWindow();
    }

    private static void ShowPlayer(Entity player)
    {
        ref var transform = ref player.Get<Transform>();
        var position = transform.Matrix.Translation;
        if (EditorUi.VectorField("Player"u8, ref position))
        {
            transform.Matrix.Translation = position;
        }

        EditorUi.Tooltip("Where the player that the camera follows is in the arena"u8);
    }
}
