// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.
namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int LargestBadgeCount = 99;
    private const float BadgeHeight = 16;
    private const float BadgeDotSize = 8;
    private const float BadgeCornerOffset = 6;
    private const float BadgeDotCornerOffset = 2;

    public static void Badge(int count)
    {
        Badge(count, UiBadgeStatus.Neutral);
    }

    public static void Badge(int count, UiBadgeStatus status)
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

    public static void BadgeDot(UiBadgeStatus status)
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

    private static ReadOnlySpan<byte> WriteBadgeText(int count)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = count > LargestBadgeCount
            ? state.Text.AppendFormat("{0}+"u8, LargestBadgeCount)
            : state.Text.AppendFormat("{0}"u8, count);
        return state.Text.AsUtf8();
    }

    private static float GetBadgeWidth(ReadOnlySpan<byte> text)
    {
        return Math.Max(BadgeHeight, MeasureText(text, UiTextStyle.PanelTitle).X + (UiSizes.Space1 * 2));
    }

    private static void DrawBadge(
        in UiRectangle badge,
        ReadOnlySpan<byte> text,
        UiBadgeStatus status)
    {
        AddRoundRectangle(badge, BadgeHeight / 2, GetBadgeColor(status));
        var textLeft = (badge.Size.X - MeasureText(text, UiTextStyle.PanelTitle).X) / 2;
        var textTop = (BadgeHeight - UiTextStyles.GetHeight(UiTextStyle.PanelTitle)) / 2;
        AddText(
            badge.Position + new Vector2(textLeft, textTop),
            text,
            UiTextStyle.PanelTitle,
            status == UiBadgeStatus.Neutral ? UiColors.BackgroundViewport : UiColors.OnStatus);
    }

    private static bool TryTakeBadge()
    {
        ref var state = ref State;
        ref var lastItem = ref GetLayout(ref state).LastItem;
        if (state.WindowIndex < 0 || !lastItem.IsPlaced)
        {
            Checks.Fail("Ui.Badge goes after the widget that it's for, in the same window."u8);
            return false;
        }

        if (lastItem.HasBadge)
        {
            Checks.Fail("Ui.Badge was called twice after one widget: a widget has one badge."u8);
            return false;
        }

        lastItem.HasBadge = true;
        return true;
    }

    private static UiRectangle PlaceBadge(
        in UiItem item,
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

    private static Vector4 GetBadgeColor(UiBadgeStatus status)
    {
        return status switch
        {
            UiBadgeStatus.Error => UiColors.Error,
            UiBadgeStatus.Warning => UiColors.Warning,
            UiBadgeStatus.Success => UiColors.Success,
            _ => UiColors.Text
        };
    }
}
