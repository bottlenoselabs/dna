// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private static float CardPadding => Sizes.Space2;

    public static void BeginCard(float height)
    {
        ref var state = ref State;
        ref var layout = ref GetLayout(ref state);
        if (state.WindowIndex < 0 || layout.IsInCard)
        {
            Checks.Fail("EditorUi.BeginCard goes in a window, and after the EditorUi.EndCard of the card before it."u8);
            return;
        }

        var card = new UiRectangle
        {
            Position = layout.Cursor,
            Size = new Vector2(layout.ContentWidth - layout.Indent, height)
        };
        if (height > 0 && Ui.IsInClip(card))
        {
            AddRoundRectangle(card, Sizes.RadiusMedium, Ui.Colors.BackgroundRaised);
        }

        layout.IsInCard = true;
        layout.IsSameLine = false;
        layout.CardTop = card.Position.Y;
        layout.ContentRightOutsideCard = layout.ContentMax.X;
        layout.Indent += CardPadding;
        layout.ContentWidth -= CardPadding;
        layout.Cursor = card.Position + new Vector2(CardPadding);
        layout.ContentMax = new Vector2(layout.Cursor.X, layout.ContentMax.Y);
    }

    public static float EndCard()
    {
        ref var layout = ref GetLayout(ref State);
        if (!layout.IsInCard)
        {
            Checks.Fail("EditorUi.EndCard was called without an EditorUi.BeginCard."u8);
            return 0;
        }

        layout.IsInCard = false;
        layout.Indent -= CardPadding;
        layout.ContentWidth += CardPadding;
        var bottom = layout.Cursor.Y - layout.ItemSpacingY + CardPadding;
        var right = Math.Max(layout.ContentRightOutsideCard, layout.ContentMax.X + CardPadding);
        layout.ContentMax = new Vector2(right, Math.Max(layout.ContentMax.Y, bottom));
        layout.Cursor = new Vector2(layout.ContentTopLeft.X + layout.Indent, bottom + layout.ItemSpacingY);
        layout.IsSameLine = false;
        layout.IsRowFull = true;
        return bottom - layout.CardTop;
    }
}
