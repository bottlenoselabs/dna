// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int PopupCount = 1;
    private const int PopupIndex = 0;
    private const float PopupPadding = UiSizes.Space1;
    private const float PopupGap = 2;
    private const float PopupScreenMargin = UiSizes.Space1;
    private const float PopupInset = (PopupPadding + UiSizes.BorderWidth) * 2;
    private const float SmallestPopupHeight = PopupInset + UiSizes.RowHeight;

    private static void InitializePopups()
    {
        ref var state = ref State;
        var popup = new UiWindow { IsPopup = true };
        _ = state.Windows.Add(popup);
        state.OpenPopupId = 0;
        state.OuterWindowIndex = -1;
        state.HighlightedId = 0;
    }

    private static bool IsInPopup(ref UiState state)
    {
        return state.WindowIndex == PopupIndex;
    }

    private static bool HandlePopup(
        uint id,
        bool isAnchorClicked,
        bool isAnchorHovered)
    {
        ref var state = ref State;
        var isOpen = state.OpenPopupId == id;
        if (isAnchorClicked && !isOpen)
        {
            state.OpenPopupId = id;
            return true;
        }

        var isPressedElsewhere = state.IsPressed && !isAnchorHovered && state.WindowUnderMouseId != id;
        if (isOpen && (isAnchorClicked || isPressedElsewhere))
        {
            ClosePopup();
            return false;
        }

        return isOpen;
    }

    private static void BeginPopup(uint id, in UiRectangle anchor)
    {
        ref var state = ref State;
        ref var popup = ref state.Windows[PopupIndex];
        if (popup.Id != id)
        {
            popup = new UiWindow
            {
                Id = id,
                IsPopup = true
            };
        }

        popup.IsHidden = popup.LastFrame == 0;
        popup.LastFrame = state.FrameCount;
        state.OuterWindowIndex = state.WindowIndex;
        state.WindowIndex = PopupIndex;
        StartQuadRun(PopupIndex);
        PushHash(id);
        var screen = new UiRectangle { Size = Size };
        AddClip(screen);
        var frame = GetPopupFrame(popup, anchor);
        AddShadow(frame);
        AddBorderedRectangle(
            frame,
            UiSizes.RadiusLarge,
            UiColors.BackgroundRaised,
            UiColors.BorderStrong);
        popup.Position = frame.Position + new Vector2(UiSizes.BorderWidth);
        popup.Size = frame.Size - new Vector2(UiSizes.BorderWidth * 2);
        var content = new UiRectangle
        {
            Position = popup.Position + new Vector2(PopupPadding),
            Size = popup.Size - new Vector2(PopupPadding * 2)
        };
        if (Scroll(
            ref popup,
            GetWindowRectangle(popup),
            PopupPadding))
        {
            content = content with
            {
                Size = content.Size - new Vector2(ScrollbarWidth, 0)
            };
        }

        state.Options = default;
        PushClip(content);
        BeginLayout(
            content.Position - new Vector2(0, popup.Scroll),
            content.Size.X,
            0);
    }

    private static void EndPopup()
    {
        ref var state = ref State;
        state.Windows[PopupIndex].ContentSize = EndLayout();
        PopClip();
        PopClip();
        state.Ids.RemoveAt(state.Ids.Count - 1);
        state.WindowIndex = state.OuterWindowIndex;
        StartQuadRun(state.OuterWindowIndex);
    }

    private static void ClosePopup()
    {
        ref var state = ref State;
        state.OpenPopupId = 0;
        state.Windows[PopupIndex].LastFrame = 0;
        state.HighlightedId = 0;
    }

    private static void ClosePopupThatWasntShown()
    {
        ref var state = ref State;
        if (state.OpenPopupId != 0 && state.Windows[PopupIndex].LastFrame != state.FrameCount - 1)
        {
            ClosePopup();
        }
    }

    private static UiRectangle GetPopupFrame(in UiWindow popup, in UiRectangle anchor)
    {
        var scrollbarWidth = popup.IsScrolling ? ScrollbarWidth : 0;
        var width = Math.Max(popup.ContentSize.X + scrollbarWidth + PopupInset, anchor.Size.X);
        var wantedHeight = popup.ContentSize.Y + PopupInset;
        var topBelow = anchor.Position.Y + anchor.Size.Y + PopupGap;
        var roomBelow = Size.Y - PopupScreenMargin - topBelow;
        var roomAbove = anchor.Position.Y - PopupGap - PopupScreenMargin;
        var isBelow = wantedHeight <= roomBelow || roomBelow >= roomAbove;
        var room = isBelow ? roomBelow : roomAbove;
        var height = Math.Max(Math.Min(wantedHeight, room), SmallestPopupHeight);
        var top = isBelow ? topBelow : anchor.Position.Y - PopupGap - height;
        var rightmost = Math.Max(Size.X - PopupScreenMargin - width, PopupScreenMargin);
        var left = Math.Clamp(anchor.Position.X, PopupScreenMargin, rightmost);
        return new UiRectangle
        {
            Position = new Vector2(left, top),
            Size = new Vector2(width, height)
        };
    }
}
