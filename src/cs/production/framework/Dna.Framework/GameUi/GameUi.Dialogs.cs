// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private const float DialogWidth = 840;
    private const float DialogPadding = 40;
    private const float DialogTitleScale = 0.8f;
    private const float DialogTitleHeight = 40;
    private const float DialogButtonHeight = 64;
    private const float DialogButtonsSpacing = 32;
    private const float DialogKeysSpacing = 24;
    private const float DialogBorderWidth = 2;

    public static bool Dialog(
        StringSpan title,
        StringSpan text,
        StringSpan confirm,
        ref bool isOpen)
    {
        return Dialog(
            title,
            text,
            confirm,
            ref isOpen,
            default);
    }

    public static bool Dialog(
        StringSpan title,
        StringSpan text,
        StringSpan confirm,
        ref bool isOpen,
        in GameUiDialogOptions options)
    {
        ref var state = ref Ui.State;
        ref var screen = ref state.GameScreen;
        if (!IsInScreen(ref state) || screen.IsMenuOpen)
        {
            Checks.Fail("GameUi.Dialog goes between GameUi.BeginScreen and GameUi.EndScreen, after GameUi.EndMenu."u8);
            return false;
        }

        var isUnderQuitDialog = screen.IsQuitDialog && IsUnderDialog(ref state);
        if (!isOpen || isUnderQuitDialog)
        {
            return false;
        }

        screen.IsQuitDialog = false;
        return ShowDialog(
            title,
            text,
            confirm,
            ref isOpen,
            options);
    }

    public static void QuitDialog(StringSpan text)
    {
        ref var state = ref Ui.State;
        if (Ui.IsInLayer)
        {
            Checks.Fail("GameUi.QuitDialog goes outside any window, menu, dropdown or game screen."u8);
            return;
        }

        if (!App.IsQuitAsked || Ui.IsUnderModal(ref state, UiLayerLevel.GameScreen))
        {
            return;
        }

        if (IsScreenShown(ref state))
        {
            BeginScreenAgain(ref state);
        }
        else
        {
            BeginScreen("##Quit"u8);
        }

        state.GameScreen.IsQuitDialog = true;
        var isOpen = true;
        var options = new GameUiDialogOptions { IsDanger = true };
        var isConfirmed = ShowDialog(
            "Quit without saving?"u8,
            text,
            "Quit without saving"u8,
            ref isOpen,
            options);
        EndScreen();
        if (isConfirmed)
        {
            App.QuitWithoutSaving();
        }
        else if (!isOpen)
        {
            App.CancelQuit();
        }
    }

    private static bool ShowDialog(
        StringSpan title,
        StringSpan text,
        StringSpan confirm,
        ref bool isOpen,
        in GameUiDialogOptions options)
    {
        ref var state = ref Ui.State;
        ref var screen = ref state.GameScreen;
        var id = Ui.GetId(title);
        var isNew = !IsUnderDialog(ref state) || screen.DialogId != id;
        if (!isNew && IsCancelled(ref state))
        {
            isOpen = false;
            CloseDialog(ref state);
            return false;
        }

        if (isNew)
        {
            TakeInput(ref state);
            state.FocusedId = 0;
            screen.IsConfirmFocused = false;
            screen.DialogFocusTime = state.Time - TimeSpan.FromSeconds(1);
        }

        screen.DialogId = id;
        screen.DialogFrame = state.FrameCount;
        screen.HoveredId = 0;
        state.Focusable = default;
        var lineHeight = UiTextStyles.GetLineHeight(UiTextStyle.GameBody);
        var buttonsTop = DialogPadding + DialogTitleHeight + Spacing + lineHeight + DialogButtonsSpacing;
        var keysTop = buttonsTop + DialogButtonHeight + DialogKeysSpacing;
        var boxSize = new Vector2(DialogWidth, keysTop + KeySize + DialogPadding);
        var box = new UiRectangle
        {
            Position = (screen.Size - boxSize) / 2,
            Size = boxSize
        };
        var boxOptions = new UiRectangleOptions { Corners = UiCorners.CreateRound(LargeRadius) };
        Ui.AddRectangle(new UiRectangle { Size = screen.Size }, GetScrimColor(1));
        Ui.AddRectangle(box, Ui.Colors.BackgroundPanel, boxOptions);
        var topLeft = box.Position + new Vector2(DialogPadding, DialogPadding);
        AddLine(
            topLeft,
            Ui.GetLabel(title),
            UiTextStyle.GameTitle,
            DialogTitleScale,
            Ui.Colors.Text);
        AddLine(
            topLeft + new Vector2(0, DialogTitleHeight + Spacing),
            text,
            UiTextStyle.GameBody,
            Ui.Colors.TextMuted);

        Ui.PushHash(id);
        var cancelButton = new UiRectangle
        {
            Position = new Vector2(topLeft.X, box.Position.Y + buttonsTop),
            Size = new Vector2((DialogWidth - (DialogPadding * 2) - Spacing) / 2, DialogButtonHeight)
        };
        var cancel = options.Cancel.IsEmpty ? "Cancel"u8 : options.Cancel;
        var isCancelled = DialogButton(
            cancelButton,
            cancel,
            false,
            Ui.Colors.Text);
        var confirmButton = cancelButton with { Position = cancelButton.Position + new Vector2(cancelButton.Size.X + Spacing, 0) };
        var isConfirmed = DialogButton(
            confirmButton,
            confirm,
            true,
            options.IsDanger ? Ui.Colors.Error : Ui.Colors.Text);
        Ui.PopId();
        FocusHoveredItem(ref state);

        var keyPosition = new Vector2(topLeft.X, box.Position.Y + keysTop);
        AddKey(
            ref keyPosition,
            ChangeKeys,
            "Choose"u8,
            Ui.Colors.TextMuted);
        AddKey(
            ref keyPosition,
            ConfirmKey,
            "Select"u8,
            Ui.Colors.TextMuted);
        AddKey(
            ref keyPosition,
            BackKey,
            cancel,
            Ui.Colors.TextMuted);
        if (isCancelled || isConfirmed)
        {
            isOpen = false;
            CloseDialog(ref state);
        }

        return isConfirmed;
    }

    private static bool IsUnderDialog(ref UiState state)
    {
        return state.GameScreen.DialogId != 0 && state.GameScreen.DialogFrame == state.FrameCount - 1;
    }

    private static void CloseDialog(ref UiState state)
    {
        state.GameScreen.DialogId = 0;
        state.FocusedId = 0;
        TakeInput(ref state);
    }

    private static bool DialogButton(
        in UiRectangle rectangle,
        StringSpan label,
        bool isConfirm,
        Vector4 color)
    {
        ref var state = ref Ui.State;
        var id = Ui.GetId(label);
        if (state.FocusedId == 0 && state.GameScreen.IsConfirmFocused == isConfirm)
        {
            state.FocusedId = id;
        }

        var isClicked = Ui.Press(
            id,
            rectangle,
            out var isHovered,
            out _);
        var isKeyPressed = Ui.Focus(id, out var isFocused);
        HoverItem(
            ref state,
            id,
            isHovered);
        ref var screen = ref state.GameScreen;
        if (isFocused && screen.IsConfirmFocused != isConfirm)
        {
            screen.IsConfirmFocused = isConfirm;
            screen.DialogFocusTime = state.Time;
        }

        var fade = GetFade(ref state, screen.DialogFocusTime, FocusSeconds);
        var share = screen.IsConfirmFocused == isConfirm ? fade : 1 - fade;

        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(Radius),
            BorderWidth = DialogBorderWidth,
            BorderColor = Vector4.Lerp(Ui.Colors.Divider, Ui.Colors.Accent, share)
        };
        Ui.AddRectangle(rectangle, Vector4.Lerp(Ui.Colors.BackgroundPanel, Ui.Colors.BackgroundRaised, share), options);
        var textSize = Ui.MeasureText(label, UiTextStyle.GameBody);
        Ui.AddText(
            rectangle.Position + ((rectangle.Size - textSize) / 2),
            label,
            UiTextStyle.GameBody,
            color);
        return isClicked || isKeyPressed;
    }
}
