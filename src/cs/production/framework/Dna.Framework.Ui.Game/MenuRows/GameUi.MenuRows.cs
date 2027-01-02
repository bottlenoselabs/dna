// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private const int HintCapacity = 256;
    private const int RowCapacity = 8;
    private const float MenuWidth = 960;
    private const float NarrowMenuWidth = 480;
    private const float MenuPadding = 8;
    private const float RowHeight = 64;
    private const float RowTextLeft = 24;
    private const float RowValueRight = 24;
    private const float FocusBarWidth = 4;
    private const float HintLeft = 28;
    private const float ChevronSize = 20;
    private const float ChoiceWidth = 160;
    private const float SegmentPaddingX = 18;
    private const float SegmentHeight = 40;
    private const float SegmentSpacing = 4;
    private const float SegmentTextScale = 20f / 24;
    private const float SliderWidth = 260;
    private const float SliderHeight = 8;
    private const float SliderNumberWidth = 88;
    private const float DisabledOpacity = 0.45f;
    private const float FocusSeconds = 0.12f;

    public static void BeginMenu()
    {
        BeginMenu(default);
    }

    public static void BeginMenu(in GameUiMenuOptions options)
    {
        ref var state = ref Ui.State;
        ref var screen = ref Screen;
        if (!IsInScreen(ref state) || screen.IsMenuOpen || screen.AreTabsOpen)
        {
            Checks.Fail("GameUi.BeginMenu goes between GameUi.BeginScreen and GameUi.EndScreen, once, after GameUi.EndTabs."u8);
            return;
        }

        screen.IsMenuOpen = true;
        screen.RowCount = 0;
        screen.HoveredId = 0;
        screen.FocusedRowKind = GameUiMenuRowKind.Button;
        if (!screen.Hint.IsAlive)
        {
            screen.Hint = StringBounded.Create(Memory.Allocator, HintCapacity);
            screen.OtherHint = StringBounded.Create(Memory.Allocator, HintCapacity);
        }

        screen.Hint.Clear();
        screen.OtherHint.Clear();
        screen.IsHintNews = false;
        var listId = screen.HasTabs ? screen.ActiveTabId : screen.Id;
        if (screen.ListId != listId)
        {
            screen.ListId = listId;
            screen.FocusedRowId = 0;
            screen.LastFocusedRowId = 0;
            screen.WaitingRowId = 0;
            screen.ControlChange = default;
            state.FocusedId = 0;
        }

        screen.FocusedRow = state.WidgetStates.TryGetValue(new(listId), out var numbers) ? (int)numbers.X : 0;
        screen.List = new UiRectangle
        {
            Position = new Vector2(screen.Margin.X, screen.Top),
            Size = new Vector2(options.IsNarrow ? NarrowMenuWidth : MenuWidth, MenuPadding * 2)
        };
        var listOptions = new UiRectangleOptions { Corners = UiCorners.CreateRound(LargeRadius) };
        screen.ListShape = state.Shapes.Count;
        Ui.AddRectangle(screen.List, Ui.Colors.BackgroundPanel, listOptions);
    }

    public static void EndMenu()
    {
        _ = EndMenu(default);
    }

    public static bool EndMenu(StringSpan backLabel)
    {
        ref var state = ref Ui.State;
        ref var screen = ref Screen;
        if (!IsInMenu(ref state))
        {
            Checks.Fail("GameUi.EndMenu was called without a GameUi.BeginMenu."u8);
            return false;
        }

        screen.IsMenuOpen = false;
        var listBottom = screen.List.Position.Y + screen.List.Size.Y + (screen.RowCount * RowHeight);
        if (screen.ListShape < state.Shapes.Count)
        {
            ref var listShape = ref state.Shapes.Items[screen.ListShape];
            var height = (listBottom - screen.List.Position.Y) * state.Scale;
            listShape.HalfSize.Y = height / 2;
            listShape.Center.Y = (screen.List.Position.Y * state.Scale) + listShape.HalfSize.Y;
        }

        if (screen.IsHintNews)
        {
            _ = screen.Hint.Append(screen.OtherHint);
        }

        AddLine(
            new Vector2(screen.Margin.X + HintLeft, listBottom + Spacing),
            screen.Hint,
            UiTextStyle.GameBody,
            screen.IsHintNews ? Ui.Colors.Text : Ui.Colors.TextMuted);
        var keyPosition = new Vector2(screen.Margin.X, screen.Size.Y - screen.Margin.Y - KeySize);
        if (IsWaitingForControl(ref state))
        {
            DimOtherRows(screen.WaitingRow);
            AddKey(
                ref keyPosition,
                screen.IsButtonWanted ? "Menu"u8 : "Esc"u8,
                false,
                "Cancel"u8,
                Ui.Colors.Text);
            return false;
        }

        AddKey(
            ref keyPosition,
            GameUiAction.Move,
            "Move"u8,
            Ui.Colors.Text);
        if (screen.FocusedRowKind != GameUiMenuRowKind.FixedControl)
        {
            AddKey(
                ref keyPosition,
                screen.FocusedRowKind == GameUiMenuRowKind.Setting ? GameUiAction.Change : GameUiAction.Confirm,
                screen.FocusedRowKind == GameUiMenuRowKind.Button ? "Select"u8 : "Change"u8,
                Ui.Colors.Text);
        }

        if (screen.HasTabs)
        {
            AddKey(
                ref keyPosition,
                GameUiAction.Previous,
                "Previous"u8,
                Ui.Colors.Text);
            AddKey(
                ref keyPosition,
                GameUiAction.Next,
                "Next"u8,
                Ui.Colors.Text);
        }

        var isBack = !backLabel.IsEmpty && AddBackKey(ref state, ref keyPosition, backLabel);
        if (IsUnderDialog(ref state))
        {
            return false;
        }

        if (state.FocusedId == 0 && state.Focusable.FirstId != 0)
        {
            state.FocusedId = state.Focusable.FirstId;
            state.Focusable.IsShown = true;
        }

        FocusHoveredItem(ref state);
        if (isBack)
        {
            TakeInput(ref state);
        }

        return isBack;
    }

    public static bool MenuButton(StringSpan label)
    {
        return MenuButton(label, default);
    }

    public static bool MenuButton(StringSpan label, in GameUiMenuRowOptions options)
    {
        if (!TryAddRow(
            label,
            options,
            GameUiMenuRowKind.Button,
            out var row,
            out var id,
            out var isFocused,
            out var isPressed))
        {
            return false;
        }

        if (options.OpensScreen)
        {
            isPressed |= GetArrows(ref Ui.State, id) > 0;
            AddChevron(
                row.Position.X + row.Size.X - RowValueRight - ChevronSize,
                row,
                UiIcon.ChevronRight,
                GetValueColor(isFocused, options.IsDisabled));
        }

        if (isPressed)
        {
            TakeInput(ref Ui.State);
        }

        return isPressed;
    }

    public static bool MenuToggle(StringSpan label, ref bool isOn)
    {
        return MenuToggle(label, ref isOn, default);
    }

    public static bool MenuToggle(
        StringSpan label,
        ref bool isOn,
        in GameUiMenuRowOptions options)
    {
        if (!TryAddRow(
            label,
            options,
            GameUiMenuRowKind.Setting,
            out var row,
            out var id,
            out _,
            out var isPressed))
        {
            return false;
        }

        var arrows = GetArrows(ref Ui.State, id);
        var isWanted = arrows != 0 ? arrows > 0 : isOn != isPressed;
        var isChanged = isWanted != isOn;
        isOn = isWanted;

        var right = row.Position.X + row.Size.X - RowValueRight;
        AddSegment(
            ref right,
            row,
            "On"u8,
            isOn,
            options.IsDisabled);
        AddSegment(
            ref right,
            row,
            "Off"u8,
            !isOn,
            options.IsDisabled);
        return isChanged;
    }

    public static int MenuChoice(StringSpan label, StringSpan value)
    {
        return MenuChoice(label, value, default);
    }

    public static int MenuChoice(
        StringSpan label,
        StringSpan value,
        in GameUiMenuRowOptions options)
    {
        if (!TryAddRow(
            label,
            options,
            GameUiMenuRowKind.Setting,
            out var row,
            out var id,
            out var isFocused,
            out var isPressed))
        {
            return 0;
        }

        ref var state = ref Ui.State;
        var valueWidth = Ui.MeasureText(value, UiTextStyle.GameBody).X;
        var room = Math.Max(ChoiceWidth, valueWidth);
        var nextLeft = row.Position.X + row.Size.X - RowValueRight - ChevronSize;
        var roomLeft = nextLeft - Spacing - room;
        var previousLeft = roomLeft - Spacing - ChevronSize;
        var color = GetValueColor(isFocused, options.IsDisabled);
        AddLine(
            new Vector2(roomLeft + ((room - valueWidth) / 2), GetLineTop(row)),
            value,
            UiTextStyle.GameBody,
            color);
        if (isFocused)
        {
            AddChevron(
                previousLeft,
                row,
                UiIcon.ChevronLeft,
                color);
            AddChevron(
                nextLeft,
                row,
                UiIcon.ChevronRight,
                color);
        }

        var arrows = GetArrows(ref state, id);
        if (arrows != 0)
        {
            return Math.Sign(arrows);
        }

        var isPreviousClicked = state.IsReleased && state.MousePosition.X >= previousLeft && state.MousePosition.X < roomLeft + (room / 2);
        return isPressed ? (isPreviousClicked ? -1 : 1) : 0;
    }

    public static bool MenuSlider(
        StringSpan label,
        ref float value,
        in GameUiMenuSliderOptions options)
    {
        var rowOptions = new GameUiMenuRowOptions { Hint = options.Hint };
        if (!TryAddRow(
            label,
            rowOptions,
            GameUiMenuRowKind.Setting,
            out var row,
            out var id,
            out var isFocused,
            out var isPressed))
        {
            return false;
        }

        ref var state = ref Ui.State;
        var right = row.Position.X + row.Size.X - RowValueRight;
        var rail = new UiRectangle
        {
            Position = new Vector2(right - SliderNumberWidth - Spacing - SliderWidth, row.Position.Y + ((RowHeight - SliderHeight) / 2)),
            Size = new Vector2(SliderWidth, SliderHeight)
        };
        var range = options.Maximum - options.Minimum;
        var step = options.Step > 0 ? options.Step : 1;
        var wanted = value + (GetArrows(ref state, id) * step);
        var isRailClicked = isPressed && state.IsReleased && IsOnRail(ref state, rail);
        if (IsSliderDragged(ref state, id, rail) || isRailClicked)
        {
            wanted = options.Minimum + ((state.MousePosition.X - rail.Position.X) / rail.Size.X * range);
        }

        var stepped = options.Minimum + (MathF.Round((wanted - options.Minimum) / step) * step);
        var changed = Math.Clamp(stepped, options.Minimum, Math.Max(options.Minimum, options.Maximum));
        var isChanged = wanted != value && changed != value;
        if (isChanged)
        {
            value = changed;
        }

        var railOptions = new UiRectangleOptions { Corners = UiCorners.CreateRound(SliderHeight / 2) };
        Ui.AddRectangle(rail, Ui.Colors.BackgroundViewport, railOptions);
        var share = range > 0 ? Math.Clamp((value - options.Minimum) / range, 0, 1) : 0;
        var filled = rail with { Size = new Vector2(rail.Size.X * share, rail.Size.Y) };
        Ui.AddRectangle(filled, Ui.Colors.ToggleOn, railOptions);
        state.Text.Clear();
        _ = state.Text.AppendFormat("{0:F0}"u8, value);
        _ = state.Text.Append(options.Unit);
        var number = state.Text.ToStringSpan();
        AddLine(
            new Vector2(right - Ui.MeasureText(number, UiTextStyle.GameValue).X, GetLineTop(row)),
            number,
            UiTextStyle.GameValue,
            GetValueColor(isFocused, false));
        return isChanged;
    }

    private static bool TryAddRow(
        StringSpan label,
        in GameUiMenuRowOptions options,
        GameUiMenuRowKind kind,
        out UiRectangle row,
        out uint id,
        out bool isFocused,
        out bool isPressed)
    {
        ref var state = ref Ui.State;
        ref var screen = ref Screen;
        row = default;
        id = 0;
        isFocused = false;
        isPressed = false;
        if (!IsInMenu(ref state))
        {
            Checks.Fail("A game menu's rows go between GameUi.BeginMenu and GameUi.EndMenu."u8);
            return false;
        }

        if (screen.RowCount == RowCapacity)
        {
            Checks.Fail("A game menu can have 8 rows: put the others in another screen."u8);
            return false;
        }

        var index = screen.RowCount;
        screen.RowCount++;
        id = Ui.GetId(label);
        row = new UiRectangle
        {
            Position = screen.List.Position + new Vector2(MenuPadding, MenuPadding + (index * RowHeight)),
            Size = new Vector2(screen.List.Size.X - (MenuPadding * 2), RowHeight)
        };
        if (IsWaitingForControl(ref state))
        {
            isFocused = id == screen.WaitingRowId;
        }
        else if (IsUnderDialog(ref state))
        {
            isFocused = index == screen.FocusedRow;
        }
        else if (!options.IsDisabled)
        {
            if (state.FocusedId == 0 && index >= screen.FocusedRow)
            {
                state.FocusedId = id;
            }

            var isClicked = Ui.Press(
                id,
                row,
                out var isHovered,
                out _);
            isPressed = Ui.Focus(id, out isFocused) || isClicked;
            HoverItem(
                ref state,
                id,
                isHovered);
        }

        if (isFocused)
        {
            FocusRow(
                ref state,
                id,
                index,
                options,
                kind);
        }

        AddFocus(
            ref state,
            id,
            isFocused,
            row);

        var color = options.IsDanger ? Ui.Colors.Error : Ui.Colors.Text;
        AddLine(
            new Vector2(row.Position.X + RowTextLeft, GetLineTop(row)),
            Ui.GetLabel(label),
            UiTextStyle.GameBody,
            ApplyOpacity(color, options.IsDisabled ? DisabledOpacity : 1));
        return true;
    }

    private static void FocusRow(
        ref UiState state,
        uint id,
        int index,
        in GameUiMenuRowOptions options,
        GameUiMenuRowKind kind)
    {
        ref var screen = ref Screen;
        if (index != screen.FocusedRow)
        {
            screen.FocusedRow = index;
            Ui.SetWidgetNumbers(screen.ListId, new Vector2(index, 0));
        }

        screen.FocusedRowKind = kind;
        _ = screen.Hint.Append(options.Hint);
        if (screen.FocusedRowId == id)
        {
            return;
        }

        var isFirst = screen.FocusedRowId == 0;
        screen.LastFocusedRowId = screen.FocusedRowId;
        screen.FocusedRowId = id;
        screen.FocusTime = isFirst ? state.Time - TimeSpan.FromSeconds(1) : state.Time;
        screen.ControlChange.IsNoticeShown = false;
    }

    private static void AddFocus(
        ref UiState state,
        uint id,
        bool isFocused,
        in UiRectangle row)
    {
        ref var screen = ref Screen;
        var isLosingFocusNow = !isFocused && id == screen.FocusedRowId;
        var fade = GetFade(ref state, screen.FocusTime, FocusSeconds);
        var share = isFocused ? fade : id == screen.LastFocusedRowId ? 1 - fade : 0;
        if (isLosingFocusNow)
        {
            share = 1;
        }

        if (share <= 0)
        {
            return;
        }

        var rowOptions = new UiRectangleOptions { Corners = UiCorners.CreateRound(Radius) };
        Ui.AddRectangle(row, ApplyOpacity(Ui.Colors.BackgroundRaised, share), rowOptions);
        var bar = row with { Size = new Vector2(FocusBarWidth, row.Size.Y) };
        var barOptions = new UiRectangleOptions
        {
            Corners = new UiCorners
            {
                TopLeft = Radius,
                BottomLeft = Radius
            }
        };
        Ui.AddRectangle(bar, ApplyOpacity(Ui.Colors.Accent, share), barOptions);
    }

    private static bool IsInMenu(ref UiState state)
    {
        return IsInScreen(ref state) && Screen.IsMenuOpen;
    }

    private static bool IsSliderDragged(
        ref UiState state,
        uint id,
        in UiRectangle rail)
    {
        ref var screen = ref Screen;
        var isHeld = state.HeldId == id && state.IsMouseDown;
        if (isHeld && state.IsPressed && IsOnRail(ref state, rail))
        {
            screen.DraggedId = id;
        }

        if (screen.DraggedId == id && !isHeld)
        {
            screen.DraggedId = 0;
        }

        return screen.DraggedId == id;
    }

    private static bool IsOnRail(ref UiState state, in UiRectangle rail)
    {
        var fromRail = state.MousePosition.X - rail.Position.X;
        return fromRail >= -Spacing && fromRail <= rail.Size.X + Spacing;
    }

    private static bool AddBackKey(
        ref UiState state,
        ref Vector2 keyPosition,
        StringSpan label)
    {
        var topLeft = keyPosition;
        AddKey(
            ref keyPosition,
            GameUiAction.Back,
            label,
            Ui.Colors.Text);
        if (IsUnderDialog(ref state))
        {
            return false;
        }

        var key = new UiRectangle
        {
            Position = topLeft,
            Size = new Vector2(keyPosition.X - topLeft.X - KeySpacing, KeySize)
        };
        var isClicked = Ui.Press(
            Ui.GetId("GameUi.EndMenu"u8),
            key,
            out _,
            out _);
        return isClicked || IsCancelled();
    }

    private static int GetArrows(ref UiState state, uint id)
    {
        return state.Keys.Id == id ? (int)state.Keys.Arrows.X : 0;
    }

    private static float GetLineTop(in UiRectangle row)
    {
        return row.Position.Y + ((row.Size.Y - UiTextStyles.GetLineHeight(UiTextStyle.GameBody)) / 2);
    }

    private static Color GetValueColor(bool isFocused, bool isDisabled)
    {
        return ApplyOpacity(isFocused ? Ui.Colors.Text : Ui.Colors.TextMuted, isDisabled ? DisabledOpacity : 1);
    }

    private static Color ApplyOpacity(Color color, float opacity)
    {
        return color.WithOpacity(color.Opacity * opacity);
    }

    private static void AddChevron(
        float left,
        in UiRectangle row,
        UiIcon icon,
        Color color)
    {
        var box = new UiRectangle
        {
            Position = new Vector2(left, row.Position.Y),
            Size = new Vector2(ChevronSize, row.Size.Y)
        };
        Ui.AddCenteredIcon(
            box,
            icon,
            ChevronSize,
            color);
    }

    private static void AddSegment(
        ref float right,
        in UiRectangle row,
        StringSpan label,
        bool isChosen,
        bool isDisabled)
    {
        var opacity = isDisabled ? DisabledOpacity : 1;
        var textSize = Ui.MeasureText(label, UiTextStyle.GameBody) * SegmentTextScale;
        var size = new Vector2(textSize.X + (SegmentPaddingX * 2), SegmentHeight);
        var segment = new UiRectangle
        {
            Position = new Vector2(right - size.X, row.Position.Y + ((row.Size.Y - SegmentHeight) / 2)),
            Size = size
        };
        if (isChosen)
        {
            var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(Radius) };
            Ui.AddRectangle(segment, ApplyOpacity(Ui.Colors.ToggleOn, opacity), options);
        }

        Ui.AddText(
            segment.Position + ((segment.Size - textSize) / 2),
            label,
            UiTextStyle.GameBody,
            SegmentTextScale,
            ApplyOpacity(isChosen ? Ui.Colors.OnToggle : Ui.Colors.TextMuted, opacity));
        right = segment.Position.X - SegmentSpacing;
    }
}
