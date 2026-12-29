// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const float FrameMarkSize = 8;
    private const float FrameMarkRadius = 1;

    public static void BeginCapturedFrame(StringSpan title, in EditorUiCapturedFrameOptions options)
    {
        ref var state = ref State;
        ref var layout = ref GetLayout(ref state);
        if (layout.CapturedFrame.Size.Y > 0)
        {
            Checks.Fail("EditorUi.BeginCapturedFrame goes after the EditorUi.EndCapturedFrame of the frame before it."u8);
            return;
        }

        var size = new Vector2(layout.ContentWidth - layout.Indent, Sizes.HeaderHeight + options.PictureHeight);
        if (!TryPlaceItem(size, out var frame))
        {
            return;
        }

        layout.CapturedFrame = frame;
        AddRoundRectangle(frame, Sizes.RadiusMedium, Ui.Colors.BackgroundViewport);
        var header = frame with { Size = new Vector2(frame.Size.X, Sizes.HeaderHeight) };
        var headerOptions = new UiRectangleOptions { Corners = UiCorners.CreateRoundTop(Sizes.RadiusMedium) };
        Ui.AddRectangle(header, Ui.Colors.BackgroundRaised, headerOptions);

        var buttonsWidth = options.IconButtonCount * (Sizes.RowHeight + ItemSpacingX);
        var textArea = header with { Size = new Vector2(Math.Max(header.Size.X - buttonsWidth, 0), header.Size.Y) };
        Ui.PushClip(textArea);
        ShowCapturedFrameTexts(header, title, options);
        Ui.PopClip();

        layout.IsSameLine = true;
        layout.LineTop = header.Position.Y;
        layout.LineBottom = header.Position.Y + header.Size.Y;
        layout.PreviousItemRight = textArea.Position.X + textArea.Size.X - ItemSpacingX;
    }

    public static void EndCapturedFrame(GpuTexture picture)
    {
        ref var layout = ref GetLayout(ref State);
        var frame = layout.CapturedFrame;
        if (frame.Size.Y <= 0)
        {
            Checks.Fail("EditorUi.EndCapturedFrame was called without an EditorUi.BeginCapturedFrame."u8);
            return;
        }

        var body = new UiRectangle
        {
            Position = frame.Position + new Vector2(Sizes.BorderWidth, Sizes.HeaderHeight),
            Size = frame.Size - new Vector2(Sizes.BorderWidth * 2, Sizes.HeaderHeight + Sizes.BorderWidth)
        };
        if (picture.IsAlive)
        {
            Ui.AddImage(FitPicture(body, picture.Width, picture.Height), picture);
        }

        AddBorderedRectangle(
            frame,
            Sizes.RadiusMedium,
            default,
            Ui.Colors.Divider);
        layout.CapturedFrame = default;
        layout.IsSameLine = false;
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, frame.Position.Y + frame.Size.Y + layout.ItemSpacingY);
        layout.LastItem = default;
    }

    internal static UiRectangle FitPicture(
        in UiRectangle body,
        int width,
        int height)
    {
        var pictureSize = new Vector2(width, height);
        var scale = Math.Min(body.Size.X / width, body.Size.Y / height);
        var size = pictureSize * scale;
        return new UiRectangle
        {
            Position = body.Position + ((body.Size - size) / 2),
            Size = size
        };
    }

    private static void ShowCapturedFrameTexts(
        in UiRectangle header,
        StringSpan title,
        in EditorUiCapturedFrameOptions options)
    {
        var pen = header.Position + new Vector2(Sizes.Space2, HeaderTextTop);
        pen.X += AddFrameText(
            pen,
            title,
            UiTextStyle.LabelStrong,
            Ui.Colors.Text) + Sizes.Space3;
        var mark = new UiRectangle
        {
            Position = new Vector2(pen.X, header.Position.Y + ((header.Size.Y - FrameMarkSize) / 2)),
            Size = new Vector2(FrameMarkSize)
        };
        AddRoundRectangle(mark, FrameMarkRadius, Ui.Colors.Text);
        pen.X += FrameMarkSize + Sizes.Space1;
        pen.X += AddFrameText(
            pen,
            "Captured"u8,
            UiTextStyle.Label,
            Ui.Colors.Text) + Sizes.Space2;
        pen.X += AddFrameText(
            pen,
            options.Time,
            UiTextStyle.Label,
            Ui.Colors.TextMuted) + Sizes.Space3;
        _ = AddFrameText(
            pen,
            options.Facts,
            UiTextStyle.Value,
            Ui.Colors.TextMuted);
    }

    private static float AddFrameText(
        Vector2 position,
        StringSpan text,
        UiTextStyle style,
        Vector4 color)
    {
        Ui.AddText(
            position,
            text,
            style,
            color);
        return MathF.Ceiling(Ui.MeasureText(text, style).X);
    }
}
