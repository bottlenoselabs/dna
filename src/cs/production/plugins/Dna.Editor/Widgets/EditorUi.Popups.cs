// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const int PopupIndex = 0;
    private const float PopupGap = 2;

    private static float PopupPadding => Sizes.Space1;

    private static float PopupScreenMargin => Sizes.Space1;

    private static void InitializePopups()
    {
        ref var state = ref State;
        var popup = new EditorUiWindow { IsPopup = true };
        _ = state.Windows.Add(popup);
        state.OpenPopupId = 0;
        state.OuterWindowIndex = -1;
        state.HighlightedId = 0;
        state.IsInPopover = false;
        state.PopoverId = 0;
    }

    private static bool IsInPopup(ref EditorUiState state)
    {
        return state.WindowIndex == PopupIndex;
    }

    private static bool HandlePopup(
        uint id,
        bool isAnchorClicked,
        bool isAnchorHovered)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        var isOpen = state.OpenPopupId == id;
        if (isAnchorClicked && !isOpen)
        {
            SetOpenPopup(ref state, id);
            return true;
        }

        var isPressedElsewhere = ui.IsPressed && !isAnchorHovered && ui.LayerUnderMouseId != id;
        if (isOpen && (isAnchorClicked || isPressedElsewhere))
        {
            ClosePopup();
            return false;
        }

        return isOpen;
    }

    private static void BeginPopup(uint id, in UiRectangle anchor)
    {
        BeginPopup(
            id,
            anchor,
            PopupPadding,
            0);
    }

    private static void BeginPopup(
        uint id,
        in UiRectangle anchor,
        float padding,
        float itemSpacingY)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        ref var popup = ref state.Windows[PopupIndex];
        if (popup.Id != id)
        {
            popup = new EditorUiWindow
            {
                Id = id,
                IsPopup = true
            };
        }

        popup.IsHidden = popup.LastFrame == 0;
        popup.Padding = padding;
        popup.LastFrame = ui.FrameCount;
        state.OuterWindowIndex = state.WindowIndex;
        BeginWindowLayer(PopupIndex, UiLayerLevel.Popup);
        var screen = new UiRectangle { Size = Ui.Size };
        Ui.AddClip(screen);
        var frame = GetPopupFrame(popup, anchor);
        Ui.AddShadow(frame);
        AddBorderedRectangle(
            frame,
            Sizes.RadiusLarge,
            Ui.Colors.BackgroundRaised,
            Ui.Colors.BorderStrong);
        popup.Position = frame.Position + new Vector2(Sizes.BorderWidth);
        popup.Size = frame.Size - new Vector2(Sizes.BorderWidth * 2);
        var content = new UiRectangle
        {
            Position = popup.Position + new Vector2(padding),
            Size = popup.Size - new Vector2(padding * 2)
        };
        if (Scroll(
            ref popup,
            GetWindowRectangle(popup),
            padding))
        {
            content = content with
            {
                Size = content.Size - new Vector2(ScrollbarWidth, 0)
            };
        }

        state.Options = default;
        Ui.PushClip(content);
        BeginLayout(
            content.Position - new Vector2(0, popup.Scroll),
            content.Size.X,
            itemSpacingY);
    }

    private static void EndPopup()
    {
        ref var state = ref State;
        state.IsInMenu = false;
        state.IsInPopover = false;
        Ui.State.IsNextFocused = false;
        state.Windows[PopupIndex].ContentSize = EndLayout();
        Ui.PopClip();
        Ui.PopClip();
        EndWindowLayer();
        state.WindowIndex = state.OuterWindowIndex;
    }

    private static void SetOpenPopup(ref EditorUiState state, uint id)
    {
        state.OpenPopupId = id;
        Ui.State.FocusLayerId = 0;
    }

    private static void ClosePopup()
    {
        ref var state = ref State;
        Ui.HideLayer(state.Windows[PopupIndex].Id, UiLayerLevel.Popup);
        SetOpenPopup(ref state, 0);
        state.Windows[PopupIndex].LastFrame = 0;
        state.HighlightedId = 0;
    }

    private static void BeginPopups(ref EditorUiState state)
    {
        ref var ui = ref Ui.State;
        if (state.OpenPopupId == 0)
        {
            return;
        }

        var isCancelled = Ui.IsLayerCancelled(state.OpenPopupId, UiLayerLevel.Popup);
        if (isCancelled && IsPopoverOpen(ref state) && ui.FocusedId != 0)
        {
            ui.FocusedId = state.PopoverId;
        }

        var wasShown = state.Windows[PopupIndex].LastFrame == ui.FrameCount - 1;
        var isFocusElsewhere = ui.IsFocusMoved && !IsPopoverOpen(ref state);
        if (isCancelled || !wasShown || isFocusElsewhere)
        {
            ClosePopup();
        }
    }

    private static UiRectangle GetPopupFrame(in EditorUiWindow popup, in UiRectangle anchor)
    {
        var scrollbarWidth = popup.IsScrolling ? ScrollbarWidth : 0;
        var inset = (popup.Padding + Sizes.BorderWidth) * 2;
        var width = Math.Max(popup.ContentSize.X + scrollbarWidth + inset, anchor.Size.X);
        var wantedHeight = popup.ContentSize.Y + inset;
        var topBelow = anchor.Position.Y + anchor.Size.Y + PopupGap;
        var roomBelow = Ui.Size.Y - PopupScreenMargin - topBelow;
        var roomAbove = anchor.Position.Y - PopupGap - PopupScreenMargin;
        var isBelow = wantedHeight <= roomBelow || roomBelow >= roomAbove;
        var room = isBelow ? roomBelow : roomAbove;
        var height = Math.Max(Math.Min(wantedHeight, room), inset + Sizes.RowHeight);
        var top = isBelow ? topBelow : anchor.Position.Y - PopupGap - height;
        var rightmost = Math.Max(Ui.Size.X - PopupScreenMargin - width, PopupScreenMargin);
        var left = Math.Clamp(anchor.Position.X, PopupScreenMargin, rightmost);
        return new UiRectangle
        {
            Position = new Vector2(left, top),
            Size = new Vector2(width, height)
        };
    }
}
