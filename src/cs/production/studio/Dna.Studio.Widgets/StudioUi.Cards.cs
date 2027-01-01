// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    private static float CardPadding => Sizes.Space2;

    private static float CardGap => Sizes.Space2;

    public static void BeginCard(float height)
    {
        BeginCard(new StudioUiCardOptions { Height = height });
    }

    public static void BeginCard(in StudioUiCardOptions options)
    {
        ref var state = ref State;
        ref var layout = ref GetLayout(ref state);
        if (state.WindowIndex < 0 || layout.IsInCard)
        {
            Checks.Fail("StudioUi.BeginCard goes in a window, and after the StudioUi.EndCard of the card before it."u8);
            return;
        }

        var left = layout.Cursor.X;
        var rowWidth = layout.ContentWidth - layout.Indent;
        var isBesideCard = options.Width > 0
            && layout.CardRight > 0
            && layout.Cursor == layout.CursorAfterCard
            && layout.CardRight + CardGap + options.Width <= left + rowWidth;
        layout.CardRowBottom = isBesideCard ? layout.CardRowBottom : 0;
        var card = new UiRectangle
        {
            Position = isBesideCard ? new Vector2(layout.CardRight + CardGap, layout.CardTop) : layout.Cursor,
            Size = new Vector2(options.Width > 0 ? options.Width : rowWidth, options.Height)
        };
        if (options.Height > 0 && Ui.IsInClip(card))
        {
            AddCard(card, options.IsSelected);
        }

        layout.IsInCard = true;
        layout.IsSameLine = false;
        layout.CardTop = card.Position.Y;
        layout.ContentRightOutsideCard = layout.ContentMax.X;
        layout.CardRight = options.Width > 0 ? card.Position.X + card.Size.X : 0;
        layout.CardIndent = card.Position.X - left + CardPadding;
        layout.CardInset = left + rowWidth - (card.Position.X + card.Size.X) + CardPadding;
        layout.Indent += layout.CardIndent;
        layout.ContentWidth -= layout.CardInset;
        layout.Cursor = card.Position + new Vector2(CardPadding);
        layout.ContentMax = new Vector2(layout.Cursor.X, layout.ContentMax.Y);
    }

    public static float EndCard()
    {
        ref var layout = ref GetLayout(ref State);
        if (!layout.IsInCard)
        {
            Checks.Fail("StudioUi.EndCard was called without an StudioUi.BeginCard."u8);
            return 0;
        }

        layout.IsInCard = false;
        layout.Indent -= layout.CardIndent;
        layout.ContentWidth += layout.CardInset;
        var bottom = layout.Cursor.Y - layout.ItemSpacingY + CardPadding;
        var right = Math.Max(layout.ContentRightOutsideCard, layout.ContentMax.X + CardPadding);
        layout.ContentMax = new Vector2(right, Math.Max(layout.ContentMax.Y, bottom));
        layout.CardRowBottom = Math.Max(layout.CardRowBottom, bottom);
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, layout.CardRowBottom + layout.ItemSpacingY);
        layout.CursorAfterCard = layout.Cursor;
        layout.IsSameLine = false;
        layout.IsRowFull = true;
        return bottom - layout.CardTop;
    }

    private static void AddCard(in UiRectangle card, bool isSelected)
    {
        if (isSelected)
        {
            AddBorderedRectangle(
                card,
                Sizes.RadiusMedium,
                Ui.Colors.BackgroundRaised,
                Ui.Colors.ToggleOn);
        }
        else
        {
            AddRoundRectangle(card, Sizes.RadiusMedium, Ui.Colors.BackgroundRaised);
        }
    }
}
