// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    internal const int DialogIndex = 2;
    private const int DialogLayer = 2;
    private const float SmallestDialogWidth = 320;

    private static float DialogPadding => Sizes.Space4;

    private static float DialogTitleSpacing => Sizes.Space2;

    private static float DialogButtonsSpacing => Sizes.Space4;

    public static bool BeginDialog(ReadOnlySpan<byte> title, ref bool isOpen)
    {
        ref var state = ref State;
        if (state.WindowIndex >= 0)
        {
            Checks.Fail("Ui.BeginDialog goes outside any window, menu or dropdown."u8);
            return false;
        }

        if (!isOpen)
        {
            return false;
        }

        ref var dialog = ref state.Windows[DialogIndex];
        if (dialog.Id != 0 && dialog.LastFrame == state.FrameCount)
        {
            Checks.Fail("Ui.BeginDialog was called after another dialog or game screen in the same frame: show one at a time."u8);
            return false;
        }

        var id = GetId(title);
        if (state.IsDialogCancelled && dialog.Id == id)
        {
            isOpen = false;
            return false;
        }

        var isNew = dialog.Id != id || dialog.IsGameScreen;
        if (isNew)
        {
            OpenDialog(ref state, id);
        }

        state.IsDialogNew = isNew;
        state.DialogButtonCount = 0;
        state.HasDialogDangerButton = false;
        state.HasDialogPrimaryButton = false;
        state.DialogButtonsWidth = 0;
        dialog.IsHidden = isNew;
        dialog.LastFrame = state.FrameCount;
        var label = GetLabel(title);
        dialog.TitleWidth = MeasureText(label, UiTextStyle.Heading).X;
        var titleHeight = UiTextStyles.GetLineHeight(UiTextStyle.Heading) + DialogTitleSpacing;
        var contentWidth = Math.Max(Math.Max(dialog.ContentSize.X, dialog.TitleWidth), SmallestDialogWidth);
        dialog.Size = new Vector2(contentWidth + (DialogPadding * 2), titleHeight + dialog.ContentSize.Y + (DialogPadding * 2));
        var centered = (Size - dialog.Size) / 2;
        dialog.Position = new Vector2(MathF.Floor(centered.X), MathF.Floor(centered.Y));
        state.WindowIndex = DialogIndex;
        StartQuadRun(DialogIndex);
        PushHash(id);
        DrawDialog(dialog, label);
        PushClip(GetWindowRectangle(dialog));
        BeginLayout(
            dialog.Position + new Vector2(DialogPadding, DialogPadding + titleHeight),
            contentWidth,
            ItemSpacingY);
        return true;
    }

    public static void EndDialog()
    {
        ref var state = ref State;
        if (state.WindowIndex != DialogIndex || GameUi.IsInScreen(ref state))
        {
            Checks.Fail("Ui.EndDialog was called without a Ui.BeginDialog that returned true."u8);
            return;
        }

        var contentSize = EndLayout();
        if (state.DialogButtonCount > 0)
        {
            contentSize.X = Math.Max(state.DialogContentWidth, state.DialogButtonsWidth);
        }

        state.Windows[DialogIndex].ContentSize = contentSize;
        state.LastDialogButtonsWidth = state.DialogButtonsWidth;
        PopClip();
        PopClip();
        state.Ids.RemoveAt(state.Ids.Count - 1);
        EndWindowQuads();
    }

    public static bool DialogButton(ReadOnlySpan<byte> label)
    {
        return DialogButton(label, default);
    }

    public static bool DialogButton(ReadOnlySpan<byte> label, in UiButtonOptions options)
    {
        ref var state = ref State;
        if (state.WindowIndex != DialogIndex || GameUi.IsInScreen(ref state))
        {
            Checks.Fail("Ui.DialogButton goes between a Ui.BeginDialog that returned true and Ui.EndDialog."u8);
            return false;
        }

        state.HasDialogDangerButton |= options.Kind == UiButtonKind.Danger;
        state.HasDialogPrimaryButton |= options.Kind == UiButtonKind.Primary;
        if (state.HasDialogDangerButton && state.HasDialogPrimaryButton)
        {
            Checks.Fail("A dialog with a Danger button has no Primary button, so Enter can't choose what can't be undone."u8);
            return false;
        }

        ref var layout = ref state.WindowLayout;
        if (state.DialogButtonCount == 0)
        {
            state.DialogContentWidth = layout.ContentMax.X - layout.ContentTopLeft.X;
            var left = layout.ContentTopLeft.X + layout.ContentWidth - state.LastDialogButtonsWidth;
            layout.Cursor = new Vector2(left, layout.Cursor.Y + DialogButtonsSpacing - layout.ItemSpacingY);
        }
        else
        {
            layout.IsSameLine = true;
        }

        if (state.IsDialogNew && options.Kind == UiButtonKind.Primary && !options.IsDisabled)
        {
            state.FocusedId = GetId(label);
        }

        var isClicked = ShowButton(
            label,
            UiIcon.None,
            options,
            false,
            false);
        var spacing = state.DialogButtonCount == 0 ? 0 : ItemSpacingX;
        state.DialogButtonsWidth += spacing + layout.LastItem.Rectangle.Size.X;
        state.DialogButtonCount++;
        return isClicked;
    }

    private static void InitializeDialogs()
    {
        ref var state = ref State;
        var dialog = new UiWindow { IsDialog = true };
        _ = state.Windows.Add(dialog);
        state.IsModal = false;
        state.IsDialogCancelledSoon = false;
        state.IsDialogCancelled = false;
        state.DialogReturnFocusId = 0;
        state.LastDialogButtonsWidth = 0;
    }

    private static void BeginDialogs(ref UiState state)
    {
        state.IsDialogCancelled = state.IsDialogCancelledSoon;
        state.IsDialogCancelledSoon = false;
        ref var dialog = ref state.Windows[DialogIndex];
        state.IsModal = dialog.Id != 0 && dialog.LastFrame == state.FrameCount - 1;
        if (dialog.Id == 0 || state.IsModal)
        {
            return;
        }

        dialog = new UiWindow { IsDialog = true };
        state.FocusedId = state.DialogReturnFocusId;
        state.DialogReturnFocusId = 0;
    }

    internal static bool IsDialogShown(ref UiState state)
    {
        ref readonly var dialog = ref state.Windows[DialogIndex];
        return dialog.Id != 0 && dialog.LastFrame == state.FrameCount;
    }

    private static bool IsBlockedByDialog(ref UiState state)
    {
        return state.IsModal && state.WindowIndex >= 0 && GetLayer(state.Windows[state.WindowIndex]) < DialogLayer;
    }

    internal static void OpenDialog(ref UiState state, uint id)
    {
        ref var dialog = ref state.Windows[DialogIndex];
        if (dialog.Id == 0)
        {
            state.DialogReturnFocusId = state.FocusedId;
        }

        dialog = new UiWindow
        {
            Id = id,
            IsDialog = true
        };
        state.LastDialogButtonsWidth = 0;
        if (state.OpenPopupId != 0)
        {
            ClosePopup();
        }
    }

    private static void DrawDialog(in UiWindow dialog, ReadOnlySpan<byte> label)
    {
        var screen = new UiRectangle { Size = Size };
        AddClip(screen);
        AddRectangle(screen, Colors.Scrim);
        var frame = new UiRectangle
        {
            Position = dialog.Position - new Vector2(Sizes.BorderWidth),
            Size = dialog.Size + new Vector2(Sizes.BorderWidth * 2)
        };
        AddShadow(frame);
        AddBorderedRectangle(
            frame,
            Sizes.RadiusLarge,
            Colors.BackgroundRaised,
            Colors.BorderStrong);
        var lineHeight = UiTextStyles.GetLineHeight(UiTextStyle.Heading);
        var titleTop = MathF.Floor((lineHeight - UiTextStyles.GetHeight(UiTextStyle.Heading)) / 2);
        AddText(
            dialog.Position + new Vector2(DialogPadding, DialogPadding + titleTop),
            label,
            UiTextStyle.Heading,
            Colors.Text);
    }
}
