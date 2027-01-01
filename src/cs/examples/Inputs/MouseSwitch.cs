// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class MouseSwitch
{
    private const float CornerRadius = 5;

    private static readonly UiRectangle Rectangle = new()
    {
        Position = new Vector2(1087, 460),
        Size = new Vector2(157, 32)
    };

    public static bool IsClicked(in InputEvent inputEvent)
    {
        return inputEvent.Type == InputEventType.MouseButtonDown
            && inputEvent.MouseButton == MouseButton.Left
            && Ui.Contains(Rectangle, inputEvent.MousePosition / Ui.Scale);
    }

    public static void Draw()
    {
        Panel.DrawButton(
            Rectangle,
            UiCorners.CreateRound(CornerRadius),
            "Keep in the window"u8,
            Display.IsMouseKeptInWindow);
    }
}
