// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Hud
{
    private const int FontPixelsPerScreen = 720;
    private const int StormStep = 10;

    private static readonly Vector2 EditorPosition = new(48, 48);
    private static readonly Vector4 VersionColor = new(0x9A / 255f, 0xA1 / 255f, 0xAC / 255f, 1);

    public static void Show(
        Plugin editor,
        GpuTexture renderTarget,
        TimeSpan elapsedTime,
        World world,
        Entity player,
        ref GameClock clock)
    {
        var scale = Math.Max(1, (int)MathF.Round((float)renderTarget.Height / FontPixelsPerScreen));
        Ui.BeginFrame(
            renderTarget.Width,
            renderTarget.Height,
            scale,
            elapsedTime);
        ShowVersion();
        var editorOptions = new UiWindowOptions
        {
            Position = EditorPosition
        };
        if (!editor.BeginWindow(ref clock, editorOptions))
        {
            return;
        }

        var arenaOptions = new UiPanelOptions
        {
            IsCollapsible = true,
            IsCollapsedAtFirst = true,
            IsPadded = true
        };
        if (Ui.BeginPanel("ARENA"u8, arenaOptions))
        {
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
            ref var playerTransform = ref player.Get<Transform>();
            var playerPosition = playerTransform.Matrix.Translation;
            if (Ui.VectorField("Player"u8, ref playerPosition))
            {
                playerTransform.Matrix.Translation = playerPosition;
            }

            Ui.Tooltip("Where the player is in the arena"u8);
            Ui.Text("{0} characters"u8, CharacterFunctions.Query(world).Count);
            _ = Ui.Checkbox("Crowd"u8, ref world.Get<Crowd>().IsOn);
            Ui.Tooltip("Fills the arena with 64 characters"u8);
            Ui.EndPanel();
        }

        Animation.ShowEditorSection(world);
        Collision.ShowEditorSection(world);
        editor.EndWindow();
    }

    private static void ShowVersion()
    {
        var name = "arenaOS "u8;
        var version = GameBuild.Version;
        Span<byte> label = stackalloc byte[name.Length + version.Length];
        name.CopyTo(label);
        version.CopyTo(label[name.Length..]);
        Ui.AddMenuBarText(label, VersionColor);
    }
}
