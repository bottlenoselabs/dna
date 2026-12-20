// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Hud
{
    private const int FontPixelsPerScreen = 720;
    private const float VersionMargin = 16;

    private static readonly Vector2 EditorPosition = new(48, 48);
    private static readonly Vector4 VersionColor = new(0x9A / 255f, 0xA1 / 255f, 0xAC / 255f, 1);

    public static void Show(
        Plugin editor,
        GpuTexture renderTarget,
        TimeSpan elapsedTime,
        World world,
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
            _ = Ui.Checkbox("Bullet storm"u8, ref world.Get<BulletStorm>().IsOn);
            Ui.Tooltip("Fills the arena with 10,000 bullets"u8);
            Ui.Text("{0} characters"u8, CharacterFunctions.Query(world).Count);
            _ = Ui.Checkbox("Crowd"u8, ref world.Get<Crowd>().IsOn);
            Ui.Tooltip("Fills the arena with 64 characters"u8);
            Ui.EndPanel();
        }

        Collision2D.ShowEditorSection(world);
        editor.EndWindow();
    }

    private static void ShowVersion()
    {
        var name = "arenaOS "u8;
        var nameSize = Ui.MeasureText(name);
        var versionSize = Ui.MeasureText(GameBuild.Version);
        var labelSize = new Vector2(nameSize.X + versionSize.X, versionSize.Y);
        var labelTopLeft = Ui.Size - labelSize - new Vector2(VersionMargin, VersionMargin);
        Ui.AddText(labelTopLeft, name, VersionColor);
        Ui.AddText(labelTopLeft + new Vector2(nameSize.X, 0), GameBuild.Version, VersionColor);
    }
}
