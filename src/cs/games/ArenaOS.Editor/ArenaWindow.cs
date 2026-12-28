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

        Ui.Text("{0} bullets"u8, BulletFunctions.Query(world).Count);
        ref var storm = ref world.Get<BulletStorm>();
        _ = Ui.Checkbox("Bullet storm"u8, ref storm.IsOn);
        Ui.Tooltip("Keeps the arena filled with bullets"u8);
        var stormOptions = new UiNumberScrubberOptions
        {
            Step = StormStep,
            Maximum = BulletFunctions.MostInAStorm
        };
        _ = Ui.NumberScrubber(
            "Storm size"u8,
            ref storm.Count,
            stormOptions);
        ShowPlayer(world.Get<CameraTarget>().Entity);
        Ui.Text("{0} characters"u8, CharacterFunctions.Query(world).Count);
        _ = Ui.Checkbox("Crowd"u8, ref world.Get<Crowd>().IsOn);
        Ui.Tooltip("Fills the arena with 64 characters"u8);
        editor.EndWindow();
    }

    private static void ShowPlayer(Entity player)
    {
        ref var transform = ref player.Get<Transform>();
        var position = transform.Matrix.Translation;
        if (Ui.VectorField("Player"u8, ref position))
        {
            transform.Matrix.Translation = position;
        }

        Ui.Tooltip("Where the player is in the arena"u8);
    }
}
