// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameControlFunctions
{
    private const int ClickCapacity = 64;

    private static Vector2 OutsideStudio => new(-1);

    public static void Take(ref GameView view)
    {
        view.Control.IsTaken = view.Shown.IsAlive;
        var pointer = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = OutsideStudio
        };
        _ = Ui.HandleEvent(pointer);
    }

    public static void GiveBack(ref GameView view, in ChildProgram program)
    {
        view.Control.IsTaken = false;
        view.Control.IsReleaseDue = true;
        SendRelease(ref view, program);
    }

    public static void Update(ref GameView view, in ChildProgram program)
    {
        SendRelease(ref view, program);
        ref readonly var control = ref view.Control;
        Display.MouseArea = control.IsTaken ? control.Picture : default;
        Display.IsMouseKeptInWindow = control.IsTaken;
        Input.IsTextAlwaysWanted = control is { IsTaken: true, IsTyping: true };
    }

    public static bool TryHandle(
        ref GameView view,
        in ChildProgram program,
        in InputEvent inputEvent)
    {
        ref var control = ref view.Control;
        TrackShift(ref control, inputEvent);
        if (!control.IsTaken)
        {
            return false;
        }

        if (inputEvent.Type is InputEventType.KeyUp or InputEventType.MouseButtonUp)
        {
            _ = Ui.HandleEvent(inputEvent with { MousePosition = OutsideStudio });
        }

        var isShiftDown = control.IsLeftShiftDown || control.IsRightShiftDown;
        if (isShiftDown && inputEvent is { Type: InputEventType.KeyDown, Key: Key.Escape })
        {
            GiveBack(ref view, program);
            return true;
        }

        if (!control.IsReleaseDue)
        {
            control.IsReleaseDue = !TrySend(view, program, inputEvent);
        }

        return true;
    }

    public static void SendClick(
        in GameView view,
        in ChildProgram program,
        Vector2 mousePosition)
    {
        var mouse = new InputEvent { MousePosition = mousePosition };
        var position = ConvertToPicture(view, mouse).MousePosition;
        var request = Memory.LocalStack.CreateStringBounded(ClickCapacity);
        _ = request.AppendFormat("click {0} {1}\n"u8, (int)position.X, (int)position.Y);
        _ = program.WriteInput(request.AsUtf8());
        request.Destroy();
    }

    internal static InputEvent ConvertToPicture(in GameView view, in InputEvent inputEvent)
    {
        var picture = view.Control.Picture;
        var shown = view.Shown;
        var pixels = new Vector2(shown.Width, shown.Height);
        var scale = pixels / Vector2.Max(picture.Size, Vector2.One);
        return inputEvent with
        {
            MousePosition = Vector2.Clamp((inputEvent.MousePosition - picture.Position) * scale, Vector2.Zero, pixels - Vector2.One),
            MouseMovement = inputEvent.MouseMovement * scale
        };
    }

    private static bool TrySend(
        in GameView view,
        in ChildProgram program,
        in InputEvent inputEvent)
    {
        var request = Memory.LocalStack.CreateStringBounded(StudioConnection.MaximumEventBytes);
        StudioConnection.WriteEvent(ConvertToPicture(view, inputEvent), request);
        var isSent = !program.WriteInput(request.AsUtf8()).IsError;
        request.Destroy();
        return isSent;
    }

    private static void SendRelease(ref GameView view, in ChildProgram program)
    {
        if (view.Control.IsReleaseDue)
        {
            view.Control.IsReleaseDue = program.WriteInput("release\n"u8).IsError;
        }
    }

    private static void TrackShift(ref GameControl control, in InputEvent inputEvent)
    {
        if (inputEvent.Type is not (InputEventType.KeyDown or InputEventType.KeyUp))
        {
            return;
        }

        var isDown = inputEvent.Type == InputEventType.KeyDown;
        switch (inputEvent.Key)
        {
            case Key.LeftShift:
                control.IsLeftShiftDown = isDown;
                break;
            case Key.RightShift:
                control.IsRightShiftDown = isDown;
                break;
        }
    }
}
