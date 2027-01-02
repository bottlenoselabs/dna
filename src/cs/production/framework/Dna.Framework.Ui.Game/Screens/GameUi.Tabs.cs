// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private const float TabHeight = 44;
    private const float TabPaddingX = 20;
    private const float TabSpacing = 8;

    public static void BeginTabs()
    {
        ref var state = ref Ui.State;
        ref var screen = ref Screen;
        if (!IsInScreen(ref state) || screen.IsMenuOpen || screen.HasTabs)
        {
            Checks.Fail("GameUi.BeginTabs goes after GameUi.BeginScreen and before GameUi.BeginMenu, once."u8);
            return;
        }

        screen.AreTabsOpen = true;
        screen.HasTabs = true;
        screen.Tabs = default;
        screen.TabLeft = screen.Margin.X;
        AddTabKey(ref screen, GameUiAction.Previous);
    }

    public static bool Tab(StringSpan label, bool isActive)
    {
        ref var state = ref Ui.State;
        ref var screen = ref Screen;
        if (!IsInScreen(ref state) || !screen.AreTabsOpen)
        {
            Checks.Fail("GameUi.Tab goes between GameUi.BeginTabs and GameUi.EndTabs."u8);
            return false;
        }

        var id = Ui.GetId(label);
        var text = Ui.GetLabel(label);
        var textSize = Ui.MeasureText(text, UiTextStyle.GameLabel);
        var tab = new UiRectangle
        {
            Position = new Vector2(screen.TabLeft, screen.Top),
            Size = new Vector2(textSize.X + (TabPaddingX * 2), TabHeight)
        };
        screen.TabLeft += tab.Size.X + TabSpacing;
        var isWaiting = IsWaitingForControl(ref state);
        var isClicked = !IsUnderDialog(ref state) && Ui.Press(
            id,
            tab,
            out _,
            out _);
        var isChosen = !isActive && (isClicked || screen.TabToChooseId == id);
        if (isChosen)
        {
            TakeInput(ref state);
        }

        var isShownActive = isActive || isChosen;
        var opacity = isWaiting ? DisabledOpacity : 1;
        Ui.NoteNeighbor(
            ref screen.Tabs,
            id,
            isShownActive);
        if (isShownActive)
        {
            screen.ActiveTabId = id;
            var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(Radius) };
            Ui.AddRectangle(tab, ApplyOpacity(Ui.Colors.ToggleOn, opacity), options);
        }

        Ui.AddText(
            tab.Position + ((tab.Size - textSize) / 2),
            text,
            UiTextStyle.GameLabel,
            ApplyOpacity(isShownActive ? Ui.Colors.OnToggle : Ui.Colors.TextMuted, opacity));
        return isChosen;
    }

    public static void EndTabs()
    {
        ref var state = ref Ui.State;
        ref var screen = ref Screen;
        if (!IsInScreen(ref state) || !screen.AreTabsOpen)
        {
            Checks.Fail("GameUi.EndTabs was called without a GameUi.BeginTabs."u8);
            return;
        }

        AddTabKey(ref screen, GameUiAction.Next);
        screen.AreTabsOpen = false;
        screen.Top += TabHeight + Spacing;
    }

    private static uint GetTabToChoose(in UiNeighbors tabs, UiTabChange change)
    {
        return change switch
        {
            UiTabChange.Previous => tabs.BeforeId != 0 ? tabs.BeforeId : tabs.LastId,
            UiTabChange.Next => tabs.AfterId != 0 ? tabs.AfterId : tabs.FirstId,
            _ => 0
        };
    }

    private static void AddTabKey(ref GameUiScreen screen, GameUiAction action)
    {
        var position = new Vector2(screen.TabLeft, screen.Top + ((TabHeight - KeySize) / 2));
        var keyWidth = AddKeyCap(
            position,
            GetKeyText(action),
            false,
            ApplyOpacity(Ui.Colors.Text, IsWaitingForControl(ref Ui.State) ? DisabledOpacity : 1));
        screen.TabLeft += keyWidth + TabSpacing;
    }
}
