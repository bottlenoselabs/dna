// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float ButtonPaddingX = UiSizes.Space2;
    private const float PrimaryButtonLitBrightness = 1.1f;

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
        bool isWide)
    {
        var text = GetLabel(label);
        var isIconOnly = icon != UiIcon.None;
        var size = isIconOnly ? new Vector2(UiSizes.RowHeight) : MeasureText(text) + new Vector2(ButtonPaddingX * 2, RowTextTop * 2);
        if (!TryPlaceItem(new Vector2(size.X, Math.Max(size.Y, UiSizes.RowHeight)), out var item))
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
            content = isOn ? UiColors.BorderStrong : UiColors.TextMuted;
        }

        AddBorderedRectangle(
            item,
            UiSizes.RadiusMedium,
            fill,
            GetButtonBorder(kind, isOn, fill));
        if (isIconOnly)
        {
            AddCenteredIcon(
                item,
                icon,
                UiSizes.Icon,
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
            AddText(item.Position + new Vector2(textLeft, RowTextTop), text, content);
        }

        if (isFocused)
        {
            AddFocusOutline(
                item,
                UiSizes.RadiusMedium,
                ControlFocusOffset,
                kind == UiButtonKind.Primary ? UiColors.Text : UiColors.Accent);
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
            return isLit ? UiColors.Text : UiColors.ToggleOn;
        }

        return kind switch
        {
            UiButtonKind.Primary => isLit ? Vector4.Min(UiColors.Accent * PrimaryButtonLitBrightness, Vector4.One) : UiColors.Accent,
            UiButtonKind.Ghost => isLit ? UiColors.BackgroundRaised : default,
            UiButtonKind.Danger => isLit ? UiColors.BackgroundPanel : UiColors.BackgroundRaised,
            _ => isLit ? UiColors.Divider : UiColors.BackgroundRaised
        };
    }

    private static Vector4 GetButtonBorder(
        UiButtonKind kind,
        bool isOn,
        Vector4 fill)
    {
        if (isOn)
        {
            return UiColors.ToggleOn;
        }

        return kind is UiButtonKind.Primary or UiButtonKind.Ghost ? fill : UiColors.BorderStrong;
    }

    private static Vector4 GetButtonContent(UiButtonKind kind, bool isOn)
    {
        if (isOn)
        {
            return UiColors.OnToggle;
        }

        return kind switch
        {
            UiButtonKind.Primary => UiColors.OnAccent,
            UiButtonKind.Danger => UiColors.Error,
            _ => UiColors.Text
        };
    }
}
