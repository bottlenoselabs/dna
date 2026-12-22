// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Hud
{
    private const int FontPixelsPerScreen = 720;
    private const int StormStep = 10;
    private const float HealthMargin = 16;
    private const float HealthLabelGap = 8;

    private static readonly Vector2 HealthBarSize = new(160, 12);
    private static readonly Vector4 VersionColor = new(0x9A / 255f, 0xA1 / 255f, 0xAC / 255f, 1);
    private static readonly Vector4 HealthLabelColor = new(1, 1, 1, 1);
    private static readonly Vector4 HealthColor = new(0.9f, 0.25f, 0.25f, 1);
    private static readonly Vector4 LostHealthColor = new(0.35f, 0.08f, 0.1f, 1);

    public static GpuViewport Show(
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
        var gameArea = editor.Show(ref clock);
        Animation.ShowEditorWindow(editor, world);
        ShowArena(
            editor,
            world,
            player);
        Collision.ShowEditorWindow(editor, world);
        Maps.ShowEditorWindow(editor, world);
        ShowHealth(player.Get<Character>(), gameArea, scale);
        return gameArea;
    }

    private static void ShowHealth(
        in Character character,
        in GpuViewport gameArea,
        int scale)
    {
        var areaBottomLeft = (gameArea.Position + new Vector2(0, gameArea.Size.Y)) / scale;
        var bar = new UiRectangle
        {
            Position = areaBottomLeft + new Vector2(HealthMargin, -HealthMargin - HealthBarSize.Y),
            Size = HealthBarSize
        };
        var health = Math.Clamp(character.Health, 0, character.FullHealth);
        var healthShare = character.FullHealth > 0 ? (float)health / character.FullHealth : 0;
        var healthLeft = new UiRectangle
        {
            Position = bar.Position,
            Size = new Vector2(HealthBarSize.X * healthShare, HealthBarSize.Y)
        };
        var label = "Health"u8;
        var labelHeight = Ui.MeasureText(label).Y;
        Ui.AddText(
            bar.Position - new Vector2(0, labelHeight + HealthLabelGap),
            label,
            HealthLabelColor);
        Ui.AddRectangle(bar, LostHealthColor);
        Ui.AddRectangle(healthLeft, HealthColor);
    }

    private static void ShowArena(
        Plugin editor,
        World world,
        Entity player)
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
