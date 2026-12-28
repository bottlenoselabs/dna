// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const float PrimaryButtonLitBrightness = 1.1f;

    private static float ButtonPaddingX => Sizes.Space2;

    public static bool Button(ReadOnlySpan<byte> label)
    {
        return Button(label, default);
    }

    public static bool Button(ReadOnlySpan<byte> label, in EditorUiButtonOptions options)
    {
        return ShowButton(
            label,
            UiIcon.None,
            options,
            false,
            false);
    }

    public static bool Button(ReadOnlySpan<byte> name, UiIcon icon)
    {
        return Button(
            name,
            icon,
            default);
    }

    public static bool Button(
        ReadOnlySpan<byte> name,
        UiIcon icon,
        in EditorUiButtonOptions options)
    {
        return ShowButton(
            name,
            icon,
            options,
            false,
            false);
    }

    public static bool WideButton(ReadOnlySpan<byte> label)
    {
        return WideButton(label, default);
    }

    public static bool WideButton(ReadOnlySpan<byte> label, in EditorUiButtonOptions options)
    {
        return ShowButton(
            label,
            UiIcon.None,
            options,
            false,
            true);
    }

    public static bool ToggleButton(ReadOnlySpan<byte> label, ref bool isOn)
    {
        return ToggleButton(
            label,
            ref isOn,
            UiIcon.None,
            default);
    }

    public static bool ToggleButton(
        ReadOnlySpan<byte> label,
        ref bool isOn,
        in EditorUiButtonOptions options)
    {
        return ToggleButton(
            label,
            ref isOn,
            UiIcon.None,
            options);
    }

    public static bool ToggleButton(
        ReadOnlySpan<byte> name,
        ref bool isOn,
        UiIcon icon)
    {
        return ToggleButton(
            name,
            ref isOn,
            icon,
            default);
    }

    public static bool ToggleButton(
        ReadOnlySpan<byte> name,
        ref bool isOn,
        UiIcon icon,
        in EditorUiButtonOptions options)
    {
        var isChanged = ShowButton(
            name,
            icon,
            options,
            isOn,
            false);
        if (isChanged)
        {
            isOn = !isOn;
        }

        return isChanged;
    }

    private static bool ShowButton(
        ReadOnlySpan<byte> label,
        UiIcon icon,
        in EditorUiButtonOptions options,
        bool isOn,
        bool isWide)
    {
        var text = Ui.GetLabel(label);
        var isIconOnly = icon != UiIcon.None;
        var size = isIconOnly ? new Vector2(Sizes.RowHeight) : Ui.MeasureText(text) + new Vector2(ButtonPaddingX * 2, RowTextTop * 2);
        if (!TryPlaceItem(new Vector2(size.X, Math.Max(size.Y, Sizes.RowHeight)), out var item))
        {
            return false;
        }

        if (isWide)
        {
            item = FillRow(item);
        }

        var id = Ui.GetId(label);
        var isClicked = false;
        var isKeyPressed = false;
        var isHeld = false;
        var isFocused = false;
        bool isHovered;
        if (options.IsDisabled)
        {
            isHovered = Ui.IsHovered(item) && Ui.State.HeldId == 0;
        }
        else
        {
            isClicked = Ui.Press(
                id,
                item,
                out isHovered,
                out isHeld);
            isKeyPressed = Focus(id, item, out isFocused);
        }

        var kind = options.IsDisabled && options.Kind == EditorUiButtonKind.Primary ? EditorUiButtonKind.Default : options.Kind;
        var isLit = !options.IsDisabled && (isHovered || isHeld);
        var fill = GetButtonFill(kind, isOn, isLit);
        var content = GetButtonContent(kind, isOn);
        if (options.IsDisabled)
        {
            content = isOn ? Ui.Colors.BorderStrong : Ui.Colors.TextMuted;
        }

        AddBorderedRectangle(
            item,
            Sizes.RadiusMedium,
            fill,
            GetButtonBorder(kind, isOn, fill));
        if (isIconOnly)
        {
            Ui.AddCenteredIcon(
                item,
                icon,
                Sizes.Icon,
                content);
            ShowTooltip(
                id,
                item,
                text,
                isHovered,
                isFocused);
            GetLayout(ref State).LastItem.HasTooltip = true;
        }
        else
        {
            var widthToShare = item.Size.X - size.X;
            var textLeft = ButtonPaddingX + MathF.Floor(widthToShare / 2);
            Ui.AddText(item.Position + new Vector2(textLeft, RowTextTop), text, content);
        }

        if (isFocused)
        {
            AddFocusOutline(
                item,
                Sizes.RadiusMedium,
                ControlFocusOffset,
                kind == EditorUiButtonKind.Primary ? Ui.Colors.Text : Ui.Colors.Accent);
        }

        return isClicked || isKeyPressed;
    }

    private static UiRectangle FillRow(in UiRectangle item)
    {
        ref var layout = ref GetLayout(ref State);
        var rowRight = layout.ContentTopLeft.X + layout.ContentWidth;
        layout.IsRowFull = true;
        return item with
        {
            Size = new Vector2(Math.Max(item.Size.X, rowRight - item.Position.X), item.Size.Y)
        };
    }

    private static Vector4 GetButtonFill(
        EditorUiButtonKind kind,
        bool isOn,
        bool isLit)
    {
        if (isOn)
        {
            return isLit ? Ui.Colors.Text : Ui.Colors.ToggleOn;
        }

        return kind switch
        {
            EditorUiButtonKind.Primary => isLit ? Vector4.Min(Ui.Colors.Accent * PrimaryButtonLitBrightness, Vector4.One) : Ui.Colors.Accent,
            EditorUiButtonKind.Ghost => isLit ? Ui.Colors.BackgroundRaised : default,
            EditorUiButtonKind.Danger => isLit ? Ui.Colors.BackgroundPanel : Ui.Colors.BackgroundRaised,
            _ => isLit ? Ui.Colors.Divider : Ui.Colors.BackgroundRaised
        };
    }

    private static Vector4 GetButtonBorder(
        EditorUiButtonKind kind,
        bool isOn,
        Vector4 fill)
    {
        if (isOn)
        {
            return Ui.Colors.ToggleOn;
        }

        return kind is EditorUiButtonKind.Primary or EditorUiButtonKind.Ghost ? fill : Ui.Colors.BorderStrong;
    }

    private static Vector4 GetButtonContent(EditorUiButtonKind kind, bool isOn)
    {
        if (isOn)
        {
            return Ui.Colors.OnToggle;
        }

        return kind switch
        {
            EditorUiButtonKind.Primary => Ui.Colors.OnAccent,
            EditorUiButtonKind.Danger => Ui.Colors.Error,
            _ => Ui.Colors.Text
        };
    }
}
