// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float PrimaryButtonLitBrightness = 1.1f;

    private static float ButtonPaddingX => Sizes.Space2;

    public static bool Button(ReadOnlySpan<byte> label)
    {
        return Button(label, default);
    }

    public static bool Button(ReadOnlySpan<byte> label, in UiButtonOptions options)
    {
        return ShowButton(
            label,
            UiIcon.None,
            options,
            false,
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
        in UiButtonOptions options)
    {
        return ShowButton(
            name,
            icon,
            options,
            false,
            false,
            false);
    }

    public static bool WideButton(ReadOnlySpan<byte> label)
    {
        return WideButton(label, default);
    }

    public static bool WideButton(ReadOnlySpan<byte> label, in UiButtonOptions options)
    {
        return ShowButton(
            label,
            UiIcon.None,
            options,
            false,
            true,
            false);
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
        in UiButtonOptions options)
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
        in UiButtonOptions options)
    {
        var isChanged = ShowButton(
            name,
            icon,
            options,
            isOn,
            false,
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
        in UiButtonOptions options,
        bool isOn,
        bool isWide,
        bool isLarge)
    {
        var text = GetLabel(label);
        var isIconOnly = icon != UiIcon.None;
        var height = isLarge ? GameMenuButtonHeight : Sizes.RowHeight;
        var textStyle = isLarge ? UiTextStyle.Heading : UiTextStyle.Label;
        var textTop = (height - UiTextStyles.GetHeight(textStyle)) / 2;
        var size = isIconOnly ? new Vector2(height) : MeasureText(text, textStyle) + new Vector2(ButtonPaddingX * 2, textTop * 2);
        if (!TryPlaceItem(new Vector2(size.X, Math.Max(size.Y, height)), out var item))
        {
            return false;
        }

        if (isWide)
        {
            item = FillRow(item);
        }

        var id = GetId(label);
        var isClicked = false;
        var isKeyPressed = false;
        var isHeld = false;
        var isFocused = false;
        bool isHovered;
        if (options.IsDisabled)
        {
            isHovered = IsHovered(item) && State.HeldId == 0;
        }
        else
        {
            isClicked = Press(
                id,
                item,
                out isHovered,
                out isHeld);
            isKeyPressed = Focus(id, item, out isFocused);
        }

        var kind = options.IsDisabled && options.Kind == UiButtonKind.Primary ? UiButtonKind.Default : options.Kind;
        var isLit = !options.IsDisabled && (isHovered || isHeld);
        var fill = GetButtonFill(kind, isOn, isLit);
        var content = GetButtonContent(kind, isOn);
        if (options.IsDisabled)
        {
            content = isOn ? Colors.BorderStrong : Colors.TextMuted;
        }

        AddBorderedRectangle(
            item,
            Sizes.RadiusMedium,
            fill,
            GetButtonBorder(kind, isOn, fill));
        if (isIconOnly)
        {
            AddCenteredIcon(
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
            AddText(
                item.Position + new Vector2(textLeft, textTop),
                text,
                textStyle,
                content);
        }

        if (isFocused)
        {
            AddFocusOutline(
                item,
                Sizes.RadiusMedium,
                ControlFocusOffset,
                kind == UiButtonKind.Primary ? Colors.Text : Colors.Accent);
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
        UiButtonKind kind,
        bool isOn,
        bool isLit)
    {
        if (isOn)
        {
            return isLit ? Colors.Text : Colors.ToggleOn;
        }

        return kind switch
        {
            UiButtonKind.Primary => isLit ? Vector4.Min(Colors.Accent * PrimaryButtonLitBrightness, Vector4.One) : Colors.Accent,
            UiButtonKind.Ghost => isLit ? Colors.BackgroundRaised : default,
            UiButtonKind.Danger => isLit ? Colors.BackgroundPanel : Colors.BackgroundRaised,
            _ => isLit ? Colors.Divider : Colors.BackgroundRaised
        };
    }

    private static Vector4 GetButtonBorder(
        UiButtonKind kind,
        bool isOn,
        Vector4 fill)
    {
        if (isOn)
        {
            return Colors.ToggleOn;
        }

        return kind is UiButtonKind.Primary or UiButtonKind.Ghost ? fill : Colors.BorderStrong;
    }

    private static Vector4 GetButtonContent(UiButtonKind kind, bool isOn)
    {
        if (isOn)
        {
            return Colors.OnToggle;
        }

        return kind switch
        {
            UiButtonKind.Primary => Colors.OnAccent,
            UiButtonKind.Danger => Colors.Error,
            _ => Colors.Text
        };
    }
}
