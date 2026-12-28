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
        ref var screen = ref state.GameScreen;
        if (!IsInScreen(ref state) || screen.IsMenuOpen || screen.HasTabs)
        {
            Checks.Fail("GameUi.BeginTabs goes after GameUi.BeginScreen and before GameUi.BeginMenu, once."u8);
            return;
        }

        screen.AreTabsOpen = true;
        screen.HasTabs = true;
        screen.Tabs = default;
        screen.TabLeft = screen.Margin.X;
        AddTabKey(ref screen, PreviousKey);
    }

    public static bool Tab(ReadOnlySpan<byte> label, bool isActive)
    {
        ref var state = ref Ui.State;
        ref var screen = ref state.GameScreen;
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
        Ui.NoteNeighbor(
            ref screen.Tabs,
            id,
            isShownActive);
        if (isShownActive)
        {
            screen.ActiveTabId = id;
            var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(Radius) };
            Ui.AddRectangle(tab, Ui.Colors.ToggleOn, options);
        }

        Ui.AddText(
            tab.Position + ((tab.Size - textSize) / 2),
            text,
            UiTextStyle.GameLabel,
            isShownActive ? Ui.Colors.OnToggle : Ui.Colors.TextMuted);
        return isChosen;
    }

    public static void EndTabs()
    {
        ref var state = ref Ui.State;
        ref var screen = ref state.GameScreen;
        if (!IsInScreen(ref state) || !screen.AreTabsOpen)
        {
            Checks.Fail("GameUi.EndTabs was called without a GameUi.BeginTabs."u8);
            return;
        }

        AddTabKey(ref screen, NextKey);
        screen.AreTabsOpen = false;
        screen.TabToChooseId = 0;
        screen.Top += TabHeight + Spacing;
    }

    internal static void ChooseTab(ref UiState state, Key key)
    {
        ref var screen = ref state.GameScreen;
        if (!screen.HasTabs || IsDialogOpen(ref state))
        {
            return;
        }

        ref readonly var tabs = ref screen.Tabs;
        if (key is Key.Q or Key.PageUp)
        {
            screen.TabToChooseId = tabs.BeforeId != 0 ? tabs.BeforeId : tabs.LastId;
        }
        else if (key is Key.E or Key.PageDown)
        {
            screen.TabToChooseId = tabs.AfterId != 0 ? tabs.AfterId : tabs.FirstId;
        }
    }

    private static void AddTabKey(ref GameUiScreen screen, ReadOnlySpan<byte> key)
    {
        var position = new Vector2(screen.TabLeft, screen.Top + ((TabHeight - KeySize) / 2));
        screen.TabLeft += AddKeyCap(position, key, Ui.Colors.Text) + TabSpacing;
    }
}
