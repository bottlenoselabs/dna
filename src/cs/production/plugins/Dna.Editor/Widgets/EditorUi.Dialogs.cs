// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const int DialogIndex = 2;
    private const float SmallestDialogWidth = 320;

    private static float DialogPadding => Sizes.Space4;

    private static float DialogTitleSpacing => Sizes.Space2;

    private static float DialogButtonsSpacing => Sizes.Space4;

    public static bool BeginDialog(ReadOnlySpan<byte> title, ref bool isOpen)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (Ui.IsInLayer)
        {
            Checks.Fail("EditorUi.BeginDialog goes outside any window, menu or dropdown."u8);
            return false;
        }

        if (!isOpen)
        {
            return false;
        }

        ref var dialog = ref state.Windows[DialogIndex];
        if (dialog.Id != 0 && dialog.LastFrame == ui.FrameCount)
        {
            Checks.Fail("EditorUi.BeginDialog was called after another dialog in the same frame: show one at a time."u8);
            return false;
        }

        var id = Ui.GetId(title);
        if (dialog.Id == id && Ui.IsLayerCancelled(id, UiLayerLevel.Dialog))
        {
            isOpen = false;
            return false;
        }

        var isNew = dialog.Id != id;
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
        dialog.LastFrame = ui.FrameCount;
        var label = Ui.GetLabel(title);
        dialog.TitleWidth = Ui.MeasureText(label, UiTextStyle.Heading).X;
        var titleHeight = UiTextStyles.GetLineHeight(UiTextStyle.Heading) + DialogTitleSpacing;
        var contentWidth = Math.Max(Math.Max(dialog.ContentSize.X, dialog.TitleWidth), SmallestDialogWidth);
        dialog.Size = new Vector2(contentWidth + (DialogPadding * 2), titleHeight + dialog.ContentSize.Y + (DialogPadding * 2));
        var centered = (Ui.Size - dialog.Size) / 2;
        dialog.Position = new Vector2(MathF.Floor(centered.X), MathF.Floor(centered.Y));
        BeginWindowLayer(DialogIndex, UiLayerLevel.Dialog);
        DrawDialog(dialog, label);
        Ui.PushClip(GetWindowRectangle(dialog));
        BeginLayout(
            dialog.Position + new Vector2(DialogPadding, DialogPadding + titleHeight),
            contentWidth,
            ItemSpacingY);
        return true;
    }

    public static void EndDialog()
    {
        ref var state = ref State;
        if (state.WindowIndex != DialogIndex)
        {
            Checks.Fail("EditorUi.EndDialog was called without an EditorUi.BeginDialog that returned true."u8);
            return;
        }

        var contentSize = EndLayout();
        if (state.DialogButtonCount > 0)
        {
            contentSize.X = Math.Max(state.DialogContentWidth, state.DialogButtonsWidth);
        }

        state.Windows[DialogIndex].ContentSize = contentSize;
        state.LastDialogButtonsWidth = state.DialogButtonsWidth;
        Ui.PopClip();
        Ui.PopClip();
        EndWindowLayer();
    }

    public static bool DialogButton(ReadOnlySpan<byte> label)
    {
        return DialogButton(label, default);
    }

    public static bool DialogButton(ReadOnlySpan<byte> label, in EditorUiButtonOptions options)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (state.WindowIndex != DialogIndex)
        {
            Checks.Fail("EditorUi.DialogButton goes between an EditorUi.BeginDialog that returned true and EditorUi.EndDialog."u8);
            return false;
        }

        state.HasDialogDangerButton |= options.Kind == EditorUiButtonKind.Danger;
        state.HasDialogPrimaryButton |= options.Kind == EditorUiButtonKind.Primary;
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

        if (state.IsDialogNew && options.Kind == EditorUiButtonKind.Primary && !options.IsDisabled)
        {
            ui.FocusedId = Ui.GetId(label);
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
        var dialog = new EditorUiWindow { IsDialog = true };
        _ = state.Windows.Add(dialog);
        state.LastDialogButtonsWidth = 0;
    }

    private static void BeginDialogs(ref EditorUiState state)
    {
        ref var dialog = ref state.Windows[DialogIndex];
        if (dialog.Id != 0 && dialog.LastFrame != Ui.State.FrameCount - 1)
        {
            dialog = new EditorUiWindow { IsDialog = true };
        }
    }

    private static void OpenDialog(ref EditorUiState state, uint id)
    {
        ref var dialog = ref state.Windows[DialogIndex];
        dialog = new EditorUiWindow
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

    private static void DrawDialog(in EditorUiWindow dialog, ReadOnlySpan<byte> label)
    {
        var screen = new UiRectangle { Size = Ui.Size };
        Ui.AddClip(screen);
        Ui.AddRectangle(screen, Ui.Colors.Scrim);
        var frame = new UiRectangle
        {
            Position = dialog.Position - new Vector2(Sizes.BorderWidth),
            Size = dialog.Size + new Vector2(Sizes.BorderWidth * 2)
        };
        Ui.AddShadow(frame);
        AddBorderedRectangle(
            frame,
            Sizes.RadiusLarge,
            Ui.Colors.BackgroundRaised,
            Ui.Colors.BorderStrong);
        var lineHeight = UiTextStyles.GetLineHeight(UiTextStyle.Heading);
        var titleTop = MathF.Floor((lineHeight - UiTextStyles.GetHeight(UiTextStyle.Heading)) / 2);
        Ui.AddText(
            dialog.Position + new Vector2(DialogPadding, DialogPadding + titleTop),
            label,
            UiTextStyle.Heading,
            Ui.Colors.Text);
    }
}
