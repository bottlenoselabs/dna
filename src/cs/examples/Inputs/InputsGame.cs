// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal struct InputsGame : IApp
{
    private const float ValueRowHeight = 20;
    private const float ValueColumn = 64;

    private static readonly Vector2 ScreenSize = new(1280, 720);
    private static readonly Vector2 KeyboardPosition = new(24, 24);
    private static readonly Vector2 MousePosition = new(1100, 24);

    public static int Run()
    {
        var ui = Ui.Initialize(GpuPixelFormat.Bgra8Srgb);
        if (ui.IsError)
        {
            Log.Error("{0}"u8, ui.Error);
            return 1;
        }

        Input.IsTextAlwaysWanted = true;
        var input = default(PlayerInput);
        while (App.BeginFrame(out var frame))
        {
            input.AddTime(frame.ElapsedTime);
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                input.Add(inputEvent);
                if (MouseSwitch.IsClicked(inputEvent))
                {
                    Display.IsMouseKeptInWindow = !Display.IsMouseKeptInWindow;
                }
            }

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                Draw(frame, renderTarget, input);
            }

            frame.End();
        }

        return 0;
    }

    private static void Draw(
        in AppFrame frame,
        GpuTexture renderTarget,
        in PlayerInput input)
    {
        var scale = Math.Min(renderTarget.Width / ScreenSize.X, renderTarget.Height / ScreenSize.Y);
        Ui.BeginFrame(
            renderTarget.Width,
            renderTarget.Height,
            Math.Max(1, (int)scale),
            frame.ElapsedTime);
        Keyboard.Draw(input, KeyboardPosition);
        Mouse.Draw(input, MousePosition);
        DrawPanels(input, frame.MemoryCpu);
        var renderPass = new GpuRenderPass
        {
            ColorTarget = renderTarget,
            ClearColor = Ui.Colors.BackgroundViewport
        };
        frame.Commands.BeginRenderPass(renderPass);
        Ui.Draw(frame.Commands);
        frame.Commands.EndRenderPass();
    }

    private static void DrawPanels(in PlayerInput input, MemoryAllocatorLinearCpu memory)
    {
        var events = new UiRectangle
        {
            Position = new Vector2(24, 344),
            Size = new Vector2(284, 352)
        };
        input.LastEvents.Draw(Panel.Draw(events, "Last events"u8), memory);
        var gamepad = new UiRectangle
        {
            Position = new Vector2(324, 344),
            Size = new Vector2(460, 352)
        };
        var gamepadTitle = memory.CreateStringBounded(16);
        _ = gamepadTitle.Append("Gamepad "u8);
        if (input.ShownGamepadNumber > 0)
        {
            _ = gamepadTitle.Append(input.ShownGamepadNumber);
        }

        Gamepad.Draw(input, Panel.Draw(gamepad, gamepadTitle), memory);
        var text = new UiRectangle
        {
            Position = new Vector2(800, 344),
            Size = new Vector2(259, 352)
        };
        input.Text.Draw(Panel.Draw(text, "Text"u8), memory);
        var mouse = new UiRectangle
        {
            Position = new Vector2(1075, 344),
            Size = new Vector2(181, 352)
        };
        var valuePosition = Panel.Draw(mouse, "Mouse"u8);
        DrawValue(valuePosition, "Position"u8, input.MousePosition, memory);
        DrawValue(valuePosition + new Vector2(0, ValueRowHeight), "Movement"u8, input.MouseMovement, memory);
        DrawValue(valuePosition + new Vector2(0, 2 * ValueRowHeight), "Scrolled"u8, input.MouseWheel, memory);
        MouseSwitch.Draw();
    }

    private static void DrawValue(
        Vector2 position,
        StringSpan label,
        Vector2 value,
        MemoryAllocatorLinearCpu memory)
    {
        Ui.AddText(position, label, Ui.Colors.TextMuted);
        var text = memory.CreateStringBounded(32);
        _ = text.AppendFormat("{0:F1} {1:F1}"u8, value.X, value.Y);
        Ui.AddText(
            position + new Vector2(ValueColumn, 0),
            text,
            UiTextStyle.Value,
            Ui.Colors.Text);
    }
}
