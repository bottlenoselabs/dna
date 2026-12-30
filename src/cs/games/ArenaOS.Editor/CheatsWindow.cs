// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS.Editor;

internal static class CheatsWindow
{
    private const int StormStep = 10;

    public static void Show(Plugin editor, World world)
    {
        if (!editor.BeginWindow("Cheats"u8))
        {
            return;
        }

        StudioUi.Text("{0} bullets"u8, BulletFunctions.Query(world).Count);
        ref var storm = ref world.Get<BulletStorm>();
        _ = StudioUi.Checkbox("Bullet storm"u8, ref storm.IsOn);
        StudioUi.Tooltip("Keeps the map filled with bullets"u8);
        var stormOptions = new StudioUiNumberScrubberOptions
        {
            Step = StormStep,
            Maximum = BulletFunctions.MostInAStorm
        };
        _ = StudioUi.NumberScrubber(
            "Storm size"u8,
            ref storm.Count,
            stormOptions);
        var player = world.Get<CameraTarget>().Entity;
        if (player.IsAlive)
        {
            ShowPlayer(player);
        }

        StudioUi.Text("{0} characters"u8, CharacterFunctions.Query(world).Count);
        _ = StudioUi.Checkbox("Crowd"u8, ref world.Get<Crowd>().IsOn);
        StudioUi.Tooltip("Fills the map with 64 characters"u8);
        editor.EndWindow();
    }

    private static void ShowPlayer(Entity player)
    {
        ref var transform = ref player.Get<Transform>();
        var position = transform.Matrix.Translation;
        if (StudioUi.VectorField("Player"u8, ref position))
        {
            transform.Matrix.Translation = position;
        }

        StudioUi.Tooltip("Where the player that the camera follows is in the map"u8);
    }
}
