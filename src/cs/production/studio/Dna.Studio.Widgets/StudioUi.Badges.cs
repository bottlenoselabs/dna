// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.
namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    private const int LargestBadgeCount = 99;
    private const float BadgeHeight = 16;
    private const float BadgeDotSize = 8;
    private const float BadgeCornerOffset = 6;
    private const float BadgeDotCornerOffset = 2;

    public static void Badge(int count)
    {
        Badge(count, StudioUiBadgeStatus.Neutral);
    }

    public static void Badge(int count, StudioUiBadgeStatus status)
    {
        if (!TryTakeBadge() || count <= 0)
        {
            return;
        }

        ref readonly var item = ref GetLayout(ref State).LastItem;
        var text = WriteBadgeText(count);
        var badge = PlaceBadge(
            item,
            new Vector2(GetBadgeWidth(text), BadgeHeight),
            BadgeCornerOffset);
        DrawBadge(badge, text, status);
    }

    public static void BadgeDot(StudioUiBadgeStatus status)
    {
        if (!TryTakeBadge())
        {
            return;
        }

        ref readonly var item = ref GetLayout(ref State).LastItem;
        var dot = PlaceBadge(
            item,
            new Vector2(BadgeDotSize),
            BadgeDotCornerOffset);
        AddRoundRectangle(dot, BadgeDotSize / 2, GetBadgeColor(status));
    }

    private static StringSpan WriteBadgeText(int count)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = count > LargestBadgeCount
            ? state.Text.AppendFormat("{0}+"u8, LargestBadgeCount)
            : state.Text.AppendFormat("{0}"u8, count);
        return state.Text;
    }

    private static float GetBadgeWidth(StringSpan text)
    {
        return Math.Max(BadgeHeight, Ui.MeasureText(text, UiTextStyle.PanelTitle).X + (Sizes.Space1 * 2));
    }

    private static void DrawBadge(
        in UiRectangle badge,
        StringSpan text,
        StudioUiBadgeStatus status)
    {
        AddRoundRectangle(badge, BadgeHeight / 2, GetBadgeColor(status));
        var textLeft = (badge.Size.X - Ui.MeasureText(text, UiTextStyle.PanelTitle).X) / 2;
        var textTop = (BadgeHeight - UiTextStyles.GetHeight(UiTextStyle.PanelTitle)) / 2;
        Ui.AddText(
            badge.Position + new Vector2(textLeft, textTop),
            text,
            UiTextStyle.PanelTitle,
            status == StudioUiBadgeStatus.Neutral ? Ui.Colors.BackgroundViewport : Ui.Colors.OnStatus);
    }

    private static bool TryTakeBadge()
    {
        ref var state = ref State;
        ref var lastItem = ref GetLayout(ref state).LastItem;
        if (state.WindowIndex < 0 || !lastItem.IsPlaced)
        {
            Checks.Fail("StudioUi.Badge goes after the widget that it's for, in the same window."u8);
            return false;
        }

        if (lastItem.HasBadge)
        {
            Checks.Fail("StudioUi.Badge was called twice after one widget: a widget has one badge."u8);
            return false;
        }

        lastItem.HasBadge = true;
        return true;
    }

    private static UiRectangle PlaceBadge(
        in StudioUiItem item,
        Vector2 size,
        float cornerOffset)
    {
        var rectangle = item.Rectangle;
        var position = item.BadgeLeft > 0
            ? new Vector2(rectangle.Position.X + item.BadgeLeft, rectangle.Position.Y + ((rectangle.Size.Y - size.Y) / 2))
            : new Vector2(rectangle.Position.X + rectangle.Size.X + cornerOffset - size.X, rectangle.Position.Y - cornerOffset);
        return new UiRectangle
        {
            Position = position,
            Size = size
        };
    }

    private static ColorSrgb GetBadgeColor(StudioUiBadgeStatus status)
    {
        return status switch
        {
            StudioUiBadgeStatus.Error => Ui.Colors.Error,
            StudioUiBadgeStatus.Warning => Ui.Colors.Warning,
            StudioUiBadgeStatus.Success => Ui.Colors.Success,
            _ => Ui.Colors.Text
        };
    }
}
