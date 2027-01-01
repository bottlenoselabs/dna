// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class Mouse
{
    private const float NotchesPerTurnOfMark = 8;
    private const float Gap = 4;
    private const float ButtonCornerRadius = 56;
    private const float BodyCornerRadius = 64;
    private const float SideButtonCornerRadius = 5;
    private const float WheelTop = 20;

    private static readonly Vector2 ButtonSize = new(68, 96);
    private static readonly Vector2 BodySize = new(140, 176);
    private static readonly Vector2 WheelSize = new(24, 56);
    private static readonly Vector2 WheelMarkSize = new(16, 4);
    private static readonly Vector2 SideButtonSize = new(64, 30);

    public static void Draw(in PlayerInput input, Vector2 position)
    {
        var leftButton = new UiRectangle
        {
            Position = position,
            Size = ButtonSize
        };
        Panel.DrawButton(
            leftButton,
            new UiCorners { TopLeft = ButtonCornerRadius },
            "Left"u8,
            input.IsLit(MouseButton.Left));
        var rightButton = new UiRectangle
        {
            Position = position + new Vector2(BodySize.X - ButtonSize.X, 0),
            Size = ButtonSize
        };
        Panel.DrawButton(
            rightButton,
            new UiCorners { TopRight = ButtonCornerRadius },
            "Right"u8,
            input.IsLit(MouseButton.Right));
        var body = new UiRectangle
        {
            Position = position + new Vector2(0, ButtonSize.Y + Gap),
            Size = BodySize
        };
        Ui.AddRectangle(body, Ui.Colors.BackgroundRaised, new UiRectangleOptions { Corners = UiCorners.CreateRoundBottom(BodyCornerRadius) });
        DrawSideButtons(input, body.Position);
        DrawWheel(input, position + new Vector2((BodySize.X - WheelSize.X) / 2, WheelTop));
    }

    private static void DrawSideButtons(in PlayerInput input, Vector2 bodyPosition)
    {
        var forward = new UiRectangle
        {
            Position = bodyPosition + new Vector2(-8, 12),
            Size = SideButtonSize
        };
        Panel.DrawButton(
            forward,
            UiCorners.CreateRound(SideButtonCornerRadius),
            "Forward"u8,
            input.IsLit(MouseButton.Forward));
        var back = new UiRectangle
        {
            Position = forward.Position + new Vector2(0, SideButtonSize.Y + Gap),
            Size = SideButtonSize
        };
        Panel.DrawButton(
            back,
            UiCorners.CreateRound(SideButtonCornerRadius),
            "Back"u8,
            input.IsLit(MouseButton.Back));
    }

    private static void DrawWheel(in PlayerInput input, Vector2 position)
    {
        var wheel = new UiRectangle
        {
            Position = position,
            Size = WheelSize
        };
        Panel.DrawButton(
            wheel,
            UiCorners.CreateRound(WheelSize.X / 2),
            default,
            input.IsLit(MouseButton.Middle));
        var turns = -input.MouseWheel.Y / NotchesPerTurnOfMark;
        var partOfTurn = turns - MathF.Floor(turns);
        var markRange = WheelSize.Y - WheelSize.X;
        var mark = new UiRectangle
        {
            Position = position + new Vector2((WheelSize.X - WheelMarkSize.X) / 2, (WheelSize.X / 2) + (partOfTurn * markRange) - (WheelMarkSize.Y / 2)),
            Size = WheelMarkSize
        };
        Ui.AddRectangle(mark, Ui.Colors.TextMuted);
    }
}
