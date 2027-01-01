// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class Gamepad
{
    public const int MostGamepads = 4;

    private const float CornerRadius = 5;
    private const float StickRadius = 48;
    private const float StickMarkRadius = 10;
    private const float RoundButtonSize = 44;
    private const float RoundButtonDistance = 42;
    private const float ArrowSize = 32;
    private const float NumberDistance = 28;

    private static readonly Vector2 NumberSize = new(24, 20);
    private static readonly Vector2 FirstNumberPosition = new(328, -32);
    private static readonly Vector2 ShoulderSize = new(104, 30);
    private static readonly Vector2 MiddleButtonSize = new(52, 28);
    private static readonly Vector2 LeftStickCenter = new(52, 128);
    private static readonly Vector2 RightStickCenter = new(286, 232);
    private static readonly Vector2 RoundButtonsCenter = new(372, 134);
    private static readonly Vector2 ArrowsCenter = new(150, 232);

    public static void Draw(
        in PlayerInput input,
        Vector2 position,
        MemoryAllocatorLinearCpu memory)
    {
        DrawNumbers(input, position + FirstNumberPosition, memory);
        DrawButton(input, GamepadButton.LeftTrigger, position, ShoulderSize);
        DrawButton(input, GamepadButton.LeftShoulder, position + new Vector2(0, 34), ShoulderSize);
        DrawButton(input, GamepadButton.RightTrigger, position + new Vector2(332, 0), ShoulderSize);
        DrawButton(input, GamepadButton.RightShoulder, position + new Vector2(332, 34), ShoulderSize);
        DrawButton(input, GamepadButton.View, position + new Vector2(162, 34), MiddleButtonSize);
        DrawButton(input, GamepadButton.Menu, position + new Vector2(222, 34), MiddleButtonSize);
        DrawRoundButtons(input, position + RoundButtonsCenter);
        DrawArrows(input, position + ArrowsCenter);

        ref readonly var gamepad = ref input.ShownGamepad;
        DrawStick(
            position + LeftStickCenter,
            gamepad.LeftStickPosition,
            input.IsLit(GamepadButton.LeftStick));
        DrawStick(
            position + RightStickCenter,
            gamepad.RightStickPosition,
            input.IsLit(GamepadButton.RightStick));
        DrawStickPosition(position + new Vector2(8, 184), gamepad.LeftStickPosition, memory);
        DrawStickPosition(position + new Vector2(346, 224), gamepad.RightStickPosition, memory);
    }

    private static void DrawNumbers(
        in PlayerInput input,
        Vector2 position,
        MemoryAllocatorLinearCpu memory)
    {
        for (var number = 1; number <= MostGamepads; number++)
        {
            var label = memory.CreateStringBounded(1);
            _ = label.Append(number);
            var rectangle = new UiRectangle
            {
                Position = position + new Vector2((number - 1) * NumberDistance, 0),
                Size = NumberSize
            };
            Panel.DrawButton(
                rectangle,
                UiCorners.CreateRound(CornerRadius),
                label,
                input.IsConnected(number));
        }
    }

    private static void DrawRoundButtons(in PlayerInput input, Vector2 center)
    {
        DrawRoundButton(input, GamepadButton.South, center + new Vector2(0, RoundButtonDistance));
        DrawRoundButton(input, GamepadButton.East, center + new Vector2(RoundButtonDistance, 0));
        DrawRoundButton(input, GamepadButton.West, center - new Vector2(RoundButtonDistance, 0));
        DrawRoundButton(input, GamepadButton.North, center - new Vector2(0, RoundButtonDistance));
    }

    private static void DrawRoundButton(
        in PlayerInput input,
        GamepadButton button,
        Vector2 center)
    {
        Panel.DrawButton(
            CreateSquare(center, RoundButtonSize),
            UiCorners.CreateRound(RoundButtonSize / 2),
            GamepadButtonNames.Get(button),
            input.IsLit(button));
    }

    private static void DrawArrows(in PlayerInput input, Vector2 center)
    {
        DrawArrow(input, GamepadButton.UpArrow, center - new Vector2(0, ArrowSize));
        DrawArrow(input, GamepadButton.DownArrow, center + new Vector2(0, ArrowSize));
        DrawArrow(input, GamepadButton.LeftArrow, center - new Vector2(ArrowSize, 0));
        DrawArrow(input, GamepadButton.RightArrow, center + new Vector2(ArrowSize, 0));
    }

    private static void DrawArrow(
        in PlayerInput input,
        GamepadButton button,
        Vector2 center)
    {
        var size = new Vector2(ArrowSize);
        DrawButton(input, button, center - (size / 2), size);
    }

    private static void DrawButton(
        in PlayerInput input,
        GamepadButton button,
        Vector2 position,
        Vector2 size)
    {
        var rectangle = new UiRectangle
        {
            Position = position,
            Size = size
        };
        Panel.DrawButton(
            rectangle,
            UiCorners.CreateRound(CornerRadius),
            GamepadButtonNames.Get(button),
            input.IsLit(button));
    }

    private static void DrawStick(
        Vector2 center,
        Vector2 stickPosition,
        bool isPressed)
    {
        Panel.DrawButton(
            CreateSquare(center, StickRadius * 2),
            UiCorners.CreateRound(StickRadius),
            default,
            isPressed);
        var centerToMark = new Vector2(stickPosition.X, -stickPosition.Y) * (StickRadius - StickMarkRadius);
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(StickMarkRadius) };
        Ui.AddRectangle(CreateSquare(center + centerToMark, StickMarkRadius * 2), isPressed ? Ui.Colors.OnAccent : Ui.Colors.Text, options);
    }

    private static void DrawStickPosition(
        Vector2 position,
        Vector2 stickPosition,
        MemoryAllocatorLinearCpu memory)
    {
        var text = memory.CreateStringBounded(32);
        _ = text.AppendFormat("{0:F2} {1:F2}"u8, stickPosition.X, stickPosition.Y);
        Ui.AddText(
            position,
            text,
            UiTextStyle.Value,
            Ui.Colors.TextMuted);
    }

    private static UiRectangle CreateSquare(Vector2 center, float size)
    {
        return new UiRectangle
        {
            Position = center - new Vector2(size / 2),
            Size = new Vector2(size)
        };
    }
}
