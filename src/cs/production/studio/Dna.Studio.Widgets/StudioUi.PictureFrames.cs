// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    private const float PictureMarkSize = 8;
    private const float SquareMarkRadius = 1;

    private static float PictureFootHeight => Sizes.BorderWidth + (Sizes.Space1 * 2) + UiTextStyles.LabelLineHeight;

    private static float ControlButtonWidth => Ui.MeasureText("Take control"u8, UiTextStyle.Label).X + (ButtonPaddingX * 2);

    public static Vector2 PictureFramePixels
    {
        get
        {
            var size = GetPictureArea(GetFreeArea()).Size * Ui.Scale;
            return Vector2.Max(new Vector2(MathF.Floor(size.X), MathF.Floor(size.Y)), Vector2.Zero);
        }
    }

    public static StudioUiPictureAction PictureFrame(
        StringSpan title,
        GpuTexture picture,
        in StudioUiPictureFrameOptions options,
        out UiRectangle pictureArea)
    {
        pictureArea = default;
        ref var state = ref State;
        if (state.WindowIndex < FixedWindowCount || !state.Windows[state.WindowIndex].IsDocked)
        {
            Checks.Fail("StudioUi.PictureFrame goes in a window that has IsFilling."u8);
            return StudioUiPictureAction.None;
        }

        ref var window = ref state.Windows[state.WindowIndex];
        var frame = new UiRectangle
        {
            Position = window.Position,
            Size = window.Size
        };
        AddRoundRectangle(frame, Sizes.RadiusMedium, Ui.Colors.BackgroundViewport);
        var controlLeft = MathF.Floor(frame.Size.X - ControlButtonWidth - Sizes.Space1);
        ShowPictureHeader(
            frame,
            picture.IsAlive ? controlLeft : frame.Size.X,
            title,
            options);
        var area = GetPictureArea(frame);
        var action = StudioUiPictureAction.None;
        if (picture.IsAlive)
        {
            pictureArea = FitPicture(area, picture.Width, picture.Height);
            Ui.AddImage(pictureArea, picture);
            action = ShowControlButton(frame.Position + new Vector2(controlLeft, 0), options.HasControl);
            if (!options.HasControl && Ui.State.IsPressed && Ui.IsHovered(pictureArea))
            {
                action = StudioUiPictureAction.Click;
            }
        }
        else if (ShowEmptyPicture(area, options))
        {
            action = StudioUiPictureAction.Start;
        }

        var isControlled = picture.IsAlive && options.HasControl;
        if (isControlled)
        {
            ShowPictureFoot(frame);
        }

        AddBorderedRectangle(
            frame,
            Sizes.RadiusMedium,
            default,
            Ui.Colors.Divider);
        if (isControlled)
        {
            AddFocusOutline(frame, Sizes.RadiusMedium, -Sizes.FocusWidth);
        }

        return action;
    }

    public static void CapturedFrame(
        StringSpan title,
        GpuTexture picture,
        float pictureHeight,
        in StudioUiPictureFrameOptions options)
    {
        ref var layout = ref GetLayout(ref State);
        var size = new Vector2(layout.ContentWidth - layout.Indent, Sizes.HeaderHeight + pictureHeight + Sizes.BorderWidth);
        if (!TryPlaceItem(size, out var frame))
        {
            return;
        }

        AddRoundRectangle(frame, Sizes.RadiusMedium, Ui.Colors.BackgroundViewport);
        ShowPictureHeader(
            frame,
            frame.Size.X,
            title,
            options);
        if (picture.IsAlive)
        {
            var area = new UiRectangle
            {
                Position = frame.Position + new Vector2(Sizes.BorderWidth, Sizes.HeaderHeight),
                Size = new Vector2(frame.Size.X - (Sizes.BorderWidth * 2), pictureHeight)
            };
            Ui.AddImage(FitPicture(area, picture.Width, picture.Height), picture);
        }

        AddBorderedRectangle(
            frame,
            Sizes.RadiusMedium,
            default,
            Ui.Colors.Divider);
    }

    internal static UiRectangle FitPicture(
        in UiRectangle area,
        int width,
        int height)
    {
        var scale = Math.Min(area.Size.X / width, area.Size.Y / height);
        var size = new Vector2(width, height) * scale;
        return new UiRectangle
        {
            Position = area.Position + ((area.Size - size) / 2),
            Size = size
        };
    }

    private static UiRectangle GetPictureArea(in UiRectangle frame)
    {
        return new UiRectangle
        {
            Position = frame.Position + new Vector2(Sizes.BorderWidth, Sizes.HeaderHeight),
            Size = frame.Size - new Vector2(Sizes.BorderWidth * 2, Sizes.HeaderHeight + PictureFootHeight + Sizes.BorderWidth)
        };
    }

    private static void ShowPictureHeader(
        in UiRectangle frame,
        float textRight,
        StringSpan title,
        in StudioUiPictureFrameOptions options)
    {
        var header = frame with { Size = new Vector2(frame.Size.X, Sizes.HeaderHeight) };
        var headerOptions = new UiRectangleOptions { Corners = UiCorners.CreateRoundTop(Sizes.RadiusMedium) };
        Ui.AddRectangle(header, Ui.Colors.BackgroundRaised, headerOptions);
        var line = new UiRectangle
        {
            Position = header.Position + new Vector2(0, header.Size.Y - Sizes.BorderWidth),
            Size = new Vector2(header.Size.X, Sizes.BorderWidth)
        };
        Ui.AddRectangle(line, Ui.Colors.Divider);

        Ui.PushClip(header with { Size = new Vector2(textRight, header.Size.Y) });
        var pen = header.Position + new Vector2(Sizes.Space2, HeaderTextTop);
        pen.X += AddPictureText(
            pen,
            title,
            UiTextStyle.LabelStrong,
            Ui.Colors.Text) + Sizes.Space3;
        var mark = new UiRectangle
        {
            Position = new Vector2(pen.X, header.Position.Y + ((header.Size.Y - PictureMarkSize) / 2)),
            Size = new Vector2(PictureMarkSize)
        };
        AddPictureMark(mark, options.State);
        pen.X += PictureMarkSize + Sizes.Space1;
        pen.X += AddPictureText(
            pen,
            GetPictureStateName(options.State),
            UiTextStyle.Label,
            options.State == StudioUiPictureState.NotRunning ? Ui.Colors.TextMuted : Ui.Colors.Text);
        if (!options.StateNote.IsEmpty)
        {
            pen.X += Sizes.Space2;
            pen.X += AddPictureText(
                pen,
                options.StateNote,
                UiTextStyle.Label,
                Ui.Colors.TextMuted);
        }

        pen.X += Sizes.Space3;
        _ = AddPictureText(
            pen,
            options.Facts,
            UiTextStyle.Value,
            Ui.Colors.TextMuted);
        Ui.PopClip();
    }

    private static StudioUiPictureAction ShowControlButton(Vector2 headerPosition, bool hasControl)
    {
        ref var layout = ref GetLayout(ref State);
        layout.IsSameLine = false;
        layout.Cursor = headerPosition + new Vector2(0, (Sizes.HeaderHeight - Sizes.BorderWidth - Sizes.RowHeight) / 2);
        var options = new StudioUiButtonOptions { Kind = StudioUiButtonKind.Ghost };
        var isOn = hasControl;
        var isPressed = ToggleButton("Take control"u8, ref isOn, options);
        return isPressed && isOn ? StudioUiPictureAction.TakeControl : StudioUiPictureAction.None;
    }

    private static void ShowPictureFoot(in UiRectangle frame)
    {
        var foot = new UiRectangle
        {
            Position = frame.Position + new Vector2(0, frame.Size.Y - PictureFootHeight - Sizes.BorderWidth),
            Size = new Vector2(frame.Size.X, PictureFootHeight + Sizes.BorderWidth)
        };
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRoundBottom(Sizes.RadiusMedium) };
        Ui.AddRectangle(foot, Ui.Colors.BackgroundPanel, options);
        Ui.AddRectangle(foot with { Size = new Vector2(foot.Size.X, Sizes.BorderWidth) }, Ui.Colors.Divider);
        Ui.PushClip(foot);
        var textTop = Sizes.BorderWidth + Sizes.Space1 + ((UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2);
        Ui.AddText(
            foot.Position + new Vector2(Sizes.Space2, textTop),
            "Keys and the mouse go to the game. Press Shift+Esc to give them back to Studio."u8,
            Ui.Colors.TextMuted);
        Ui.PopClip();
    }

    private static void AddPictureMark(in UiRectangle mark, StudioUiPictureState state)
    {
        switch (state)
        {
            case StudioUiPictureState.Live:
                AddRoundRectangle(mark, PictureMarkSize / 2, Ui.Colors.Success);
                break;
            case StudioUiPictureState.Paused:
                AddRoundRectangle(mark, SquareMarkRadius, Ui.Colors.Warning);
                break;
            case StudioUiPictureState.Captured:
                AddRoundRectangle(mark, SquareMarkRadius, Ui.Colors.Text);
                break;
            default:
                AddBorderedRectangle(
                    mark,
                    PictureMarkSize / 2,
                    default,
                    Ui.Colors.BorderStrong);
                break;
        }
    }

    private static StringSpan GetPictureStateName(StudioUiPictureState state)
    {
        return state switch
        {
            StudioUiPictureState.Live => "Live"u8,
            StudioUiPictureState.Paused => "Paused"u8,
            StudioUiPictureState.Captured => "Captured"u8,
            _ => "Not running"u8
        };
    }

    private static bool ShowEmptyPicture(in UiRectangle area, in StudioUiPictureFrameOptions options)
    {
        var textSize = Ui.MeasureText(options.EmptyText, UiTextStyle.Label);
        var hasAction = !options.EmptyAction.IsEmpty;
        var actionHeight = hasAction ? Sizes.Space2 + Sizes.RowHeight : 0;
        var top = area.Position.Y + MathF.Floor((area.Size.Y - UiTextStyles.LabelLineHeight - actionHeight) / 2);
        var center = area.Position.X + (area.Size.X / 2);
        Ui.PushClip(area);
        Ui.AddText(new Vector2(MathF.Floor(center - (textSize.X / 2)), top), options.EmptyText, Ui.Colors.TextMuted);
        Ui.PopClip();
        if (!hasAction)
        {
            return false;
        }

        var buttonOptions = new StudioUiButtonOptions
        {
            Kind = StudioUiButtonKind.Primary,
            Icon = UiIcon.Play
        };
        var labelWidth = Ui.MeasureText(options.EmptyAction, UiTextStyle.LabelStrong).X;
        var buttonWidth = labelWidth + (ButtonPaddingX * 2) + Sizes.Icon + Sizes.Space1;
        ref var layout = ref GetLayout(ref State);
        layout.IsSameLine = false;
        layout.Cursor = new Vector2(MathF.Floor(center - (buttonWidth / 2)), top + UiTextStyles.LabelLineHeight + Sizes.Space2);
        return Button(options.EmptyAction, buttonOptions);
    }

    private static float AddPictureText(
        Vector2 position,
        StringSpan text,
        UiTextStyle style,
        Color color)
    {
        Ui.AddText(
            position,
            text,
            style,
            color);
        return MathF.Ceiling(Ui.MeasureText(text, style).X);
    }
}
