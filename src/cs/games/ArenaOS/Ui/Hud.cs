// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Hud
{
    private const int FontPixelsPerScreen = 720;
    private const float HealthLabelGap = 8;
    private const float ShareUnderMenu = 0.1f;
    private const float PauseKeyTop = 0.955f;

    private static readonly Vector2 HealthBarSize = new(160, 12);
    private static readonly Color HealthLabelColor = Color.FromHex("#ffffff"u8);
    private static readonly Color HealthColor = Color.FromHex("#e64040"u8);
    private static readonly Color LostHealthColor = Color.FromHex("#59141a"u8);

    public static void BeginUi(GpuTexture renderTarget, TimeSpan elapsedTime)
    {
        Ui.BeginFrame(
            renderTarget.Width,
            renderTarget.Height,
            GetScale(renderTarget),
            elapsedTime);
    }

    public static void ShowHealth(
        GpuTexture renderTarget,
        in GpuViewport gameArea,
        in Character character,
        float hudPercent,
        bool isOverMenuKeys)
    {
        var hudScale = hudPercent / 100;
        var safeArea = Ui.GetSafeArea(gameArea);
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

    public static void ShowEnemies(
        GpuTexture renderTarget,
        in GpuViewport gameArea,
        int count)
    {
        var text = default(StringInline);
        _ = text.AppendFormat("Enemies {0}"u8, count);
        GameUi.TextPanel(Ui.GetSafeArea(gameArea).Position / GetScale(renderTarget), text);
    }

    public static void ShowPauseKey(GpuTexture renderTarget, in GpuViewport gameArea)
    {
        var safeArea = Ui.GetSafeArea(gameArea);
        var center = safeArea.Position + (safeArea.Size * new Vector2(0.5f, PauseKeyTop));
        var key = Ui.IsGamepadUsed ? "Menu"u8 : "Esc"u8;
        GameUi.KeyPrompt(center / GetScale(renderTarget), key, App.IsMultiplayer ? "Menu"u8 : "Pause"u8);
    }

    private static int GetScale(GpuTexture renderTarget)
    {
        return Math.Max(1, (int)MathF.Round((float)renderTarget.Height / FontPixelsPerScreen));
    }
}
