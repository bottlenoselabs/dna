// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    private const float BarLabelWidth = 104;
    private const float BarHeight = 16;
    private const float SmallestBarPartWidth = 4;
    private const float BarKeySize = 10;

    public static void Bar(
        StringSpan label,
        ReadOnlySpan<StudioUiBarPart> parts,
        StringSpan text)
    {
        ref var layout = ref GetLayout(ref State);
        var width = Math.Max(layout.ContentWidth - layout.Indent, BarLabelWidth + Ui.MeasureText(text).X);
        if (!TryPlaceItem(new Vector2(width, BarHeight + UiTextStyles.LabelLineHeight), out var item))
        {
            return;
        }

        var textTop = (UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2;
        Ui.AddText(item.Position + new Vector2(0, textTop), label, Ui.Colors.Text);
        Ui.AddText(item.Position + new Vector2(BarLabelWidth, BarHeight + textTop), text, Ui.Colors.TextMuted);
        var trackLeft = item.Position.X + BarLabelWidth;
        var trackRight = item.Position.X + width;
        var left = trackLeft;
        foreach (ref readonly var part in parts)
        {
            if (part.Share <= 0)
            {
                continue;
            }

            var partWidth = Math.Max(part.Share * (trackRight - trackLeft), SmallestBarPartWidth);
            left = Math.Min(left, trackRight - partWidth);
            var rectangle = new UiRectangle
            {
                Position = new Vector2(left, item.Position.Y),
                Size = new Vector2(partWidth, BarHeight)
            };
            AddBarPart(rectangle, part.Fill);
            left += partWidth;
        }
    }

    public static void BarKey(StringSpan label, StudioUiBarFill fill)
    {
        var textLeft = BarKeySize + Sizes.Space1;
        var size = new Vector2(textLeft + Ui.MeasureText(label).X, UiTextStyles.LabelLineHeight);
        if (!TryPlaceItem(size, out var item))
        {
            return;
        }

        var key = new UiRectangle
        {
            Position = item.Position + new Vector2(0, (UiTextStyles.LabelLineHeight - BarKeySize) / 2),
            Size = new Vector2(BarKeySize)
        };
        AddBarPart(key, fill);
        var textTop = (UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2;
        Ui.AddText(item.Position + new Vector2(textLeft, textTop), label, Ui.Colors.TextMuted);
    }

    private static void AddBarPart(in UiRectangle part, StudioUiBarFill fill)
    {
        if (fill == StudioUiBarFill.Dashed)
        {
            AddDashedOutline(part, Ui.Colors.TextMuted);
            return;
        }

        Ui.AddRectangle(part, fill == StudioUiBarFill.Solid ? Ui.Colors.BorderStrong : Ui.Colors.Text);
    }
}
