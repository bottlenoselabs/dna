// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Hud
{
    private const int FontPixelsPerScreen = 720;
    private const int StormStep = 10;
    private const float HealthLabelGap = 8;
    private const float ShareUnderMenu = 0.1f;
    private const float PauseKeyTop = 0.955f;

    private static readonly Vector2 HealthBarSize = new(160, 12);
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
        Ui.BeginFrame(
            renderTarget.Width,
            renderTarget.Height,
            GetScale(renderTarget),
            elapsedTime);
        var gameArea = editor.Show(ref clock);
        Animation.ShowEditorWindow(editor, world);
        ShowArena(
            editor,
            world,
            player);
        Collision.ShowEditorWindow(editor, world);
        Maps.ShowEditorWindow(editor, world);
        return gameArea;
    }

    public static void ShowHealth(
        GpuTexture renderTarget,
        in GpuViewport gameArea,
        in Character character,
        float hudPercent,
        bool isOverMenuKeys)
    {
        var hudScale = hudPercent / 100;
        var safeArea = GameUi.GetSafeArea(gameArea);
        var underBar = isOverMenuKeys ? gameArea.Size.Y * ShareUnderMenu : 0;
        var barBottomLeft = (safeArea.Position + new Vector2(0, safeArea.Size.Y - underBar)) / GetScale(renderTarget);
        var size = HealthBarSize * hudScale;
        var bar = new UiRectangle
        {
            Position = barBottomLeft - new Vector2(0, size.Y),
            Size = size
        };
        var health = Math.Clamp(character.Health, 0, character.FullHealth);
        var healthShare = character.FullHealth > 0 ? (float)health / character.FullHealth : 0;
        var healthLeft = new UiRectangle
        {
            Position = bar.Position,
            Size = new Vector2(size.X * healthShare, size.Y)
        };
        var label = "Health"u8;
        var labelHeight = Ui.MeasureText(label).Y;
        Ui.AddText(
            bar.Position - new Vector2(0, (labelHeight + HealthLabelGap) * hudScale),
            label,
            UiTextStyle.Label,
            hudScale,
            HealthLabelColor);
        Ui.AddRectangle(bar, LostHealthColor);
        Ui.AddRectangle(healthLeft, HealthColor);
    }

    public static void ShowPauseKey(GpuTexture renderTarget, in GpuViewport gameArea)
    {
        var safeArea = GameUi.GetSafeArea(gameArea);
        var center = safeArea.Position + (safeArea.Size * new Vector2(0.5f, PauseKeyTop));
        GameUi.KeyPrompt(center / GetScale(renderTarget), "Esc"u8, "Pause"u8);
    }

    private static int GetScale(GpuTexture renderTarget)
    {
        return Math.Max(1, (int)MathF.Round((float)renderTarget.Height / FontPixelsPerScreen));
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
}
