// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private const float ReferenceWidth = 1920;
    private const float ReferenceHeight = 1080;
    private const float Spacing = 16;
    private const float KickerSpacing = 8;
    private const float TitleSpacing = 32;
    private const float DisplaySpacing = 48;
    private const float Radius = 4;
    private const float LargeRadius = 8;
    private const float LightDim = 0.5f;
    private const float DimSeconds = 0.2f;

    public static void BeginScreen(ReadOnlySpan<byte> title)
    {
        BeginScreen(title, default);
    }

    public static void BeginScreen(ReadOnlySpan<byte> title, in GameUiScreenOptions options)
    {
        ref var state = ref Ui.State;
        if (Ui.IsInLayer)
        {
            Checks.Fail("GameUi.BeginScreen goes outside any window, menu or dropdown."u8);
            return;
        }

        if (IsScreenShown(ref state))
        {
            Checks.Fail("GameUi.BeginScreen was called after another game screen in the same frame: show one at a time."u8);
            return;
        }

        ref var screen = ref state.GameScreen;
        var id = Ui.GetId(title);
        var isFirst = screen.Id == 0 || screen.LastFrame != state.FrameCount - 1;
        var isNew = isFirst || screen.Id != id;
        var layerOptions = new UiLayerOptions
        {
            Level = UiLayerLevel.GameScreen,
            IsModal = true,
            IsCancellable = true
        };
        Ui.BeginLayer(id, layerOptions);
        if (isNew)
        {
            TakeInput(ref state);
            screen.Id = id;
            state.FocusedId = 0;
            screen.ListId = 0;
            screen.IsDimLight = false;
        }

        screen.LastFrame = state.FrameCount;
        screen.UiScale = state.Scale;
        screen.UiMousePosition = state.MousePosition;
        state.Scale = GetScale(ref state);
        state.MousePosition = state.MousePixels / state.Scale;
        screen.Size = state.ScreenSize / state.Scale;
        if (state.HeldId == 0)
        {
            screen.Margin = GetMargin(ref state, screen.Size);
        }

        screen.Top = screen.Margin.Y;
        screen.IsMenuOpen = false;
        screen.AreTabsOpen = false;
        screen.HasTabs = false;
        screen.ActiveTabId = 0;
        var background = new UiRectangle { Size = screen.Size };
        Ui.AddClip(background);
        Ui.AddRectangle(background, GetScrimColor(GetDim(ref state, isFirst)));
        if (!options.Kicker.IsEmpty)
        {
            AddLine(
                new Vector2(screen.Margin.X, screen.Top),
                options.Kicker,
                UiTextStyle.GameLabel,
                Ui.Colors.TextMuted);
            screen.Top += UiTextStyles.GetLineHeight(UiTextStyle.GameLabel) + KickerSpacing;
        }

        var titleStyle = options.IsTitleLarge ? UiTextStyle.GameDisplay : UiTextStyle.GameTitle;
        AddLine(
            new Vector2(screen.Margin.X, screen.Top),
            Ui.GetLabel(title),
            titleStyle,
            Ui.Colors.Text);
        screen.Top += UiTextStyles.GetLineHeight(titleStyle) + (options.IsTitleLarge ? DisplaySpacing : TitleSpacing);
    }

    public static void EndScreen()
    {
        ref var state = ref Ui.State;
        if (!IsInScreen(ref state))
        {
            Checks.Fail("GameUi.EndScreen was called without a GameUi.BeginScreen."u8);
            return;
        }

        if (state.GameScreen.IsMenuOpen)
        {
            Checks.Fail("GameUi.BeginMenu needs a GameUi.EndMenu before GameUi.EndScreen."u8);
            state.GameScreen.IsMenuOpen = false;
        }

        if (state.GameScreen.AreTabsOpen)
        {
            Checks.Fail("GameUi.BeginTabs needs a GameUi.EndTabs before GameUi.EndScreen."u8);
            state.GameScreen.AreTabsOpen = false;
        }

        Ui.PopClip();
        state.Scale = state.GameScreen.UiScale;
        state.MousePosition = state.GameScreen.UiMousePosition;
        Ui.EndLayer(new UiRectangle { Size = Ui.Size });
    }

    private static float GetScale(ref UiState state)
    {
        return Math.Min(state.ScreenSize.X / ReferenceWidth, state.ScreenSize.Y / ReferenceHeight);
    }

    private static float GetDim(ref UiState state, bool isFirst)
    {
        ref var screen = ref state.GameScreen;
        if (isFirst)
        {
            screen.DimFrom = 0;
            screen.DimTo = 0;
        }

        var wanted = screen.IsDimLight ? LightDim : 1;
        var fade = GetFade(ref state, screen.DimTime, DimSeconds);
        var dim = screen.DimFrom + ((screen.DimTo - screen.DimFrom) * fade);
        if (wanted == screen.DimTo)
        {
            return dim;
        }

        screen.DimFrom = dim;
        screen.DimTo = wanted;
        screen.DimTime = state.Time;
        return state.IsMotionReduced ? wanted : dim;
    }

    private static float GetFade(
        ref UiState state,
        TimeSpan start,
        float seconds)
    {
        if (state.IsMotionReduced)
        {
            return 1;
        }

        var elapsedShare = Math.Clamp((float)(state.Time - start).TotalSeconds / seconds, 0, 1);
        var shareLeft = 1 - elapsedShare;
        return 1 - (shareLeft * shareLeft);
    }

    private static Vector4 GetScrimColor(float dim)
    {
        var shareSeen = 1 - (Ui.Colors.Scrim.W * dim);
        var linearShareSeen = shareSeen * shareSeen;
        var opacity = 1 - (Ui.State.ConvertsToLinear ? linearShareSeen : shareSeen);
        return Ui.Colors.Scrim with { W = opacity };
    }

    internal static bool IsScreenShown(ref UiState state)
    {
        return state.GameScreen.Id != 0 && state.GameScreen.LastFrame == state.FrameCount;
    }

    private static bool IsCancelled(ref UiState state)
    {
        return Ui.IsLayerCancelled(state.GameScreen.Id, UiLayerLevel.GameScreen);
    }

    private static bool IsDialogOpen(ref UiState state)
    {
        return state.GameScreen.DialogId != 0 && state.GameScreen.DialogFrame == state.FrameCount;
    }

    internal static bool IsInScreen(ref UiState state)
    {
        return state.LayerIndex >= 0 && state.Layers[state.LayerIndex].Level == UiLayerLevel.GameScreen;
    }

    internal static bool MovesFocus(ref UiState state, Key key)
    {
        if (!IsScreenShown(ref state))
        {
            return false;
        }

        var isUpOrDown = key is Key.UpArrow or Key.DownArrow;
        return isUpOrDown != IsDialogOpen(ref state);
    }

    private static void HoverItem(
        ref UiState state,
        uint id,
        bool isHovered)
    {
        var isMouseUsed = state.IsPressed || state.MouseMovement != Vector2.Zero;
        if (isHovered && isMouseUsed)
        {
            state.GameScreen.HoveredId = id;
        }
    }

    private static void FocusHoveredItem(ref UiState state)
    {
        if (state.GameScreen.HoveredId != 0)
        {
            state.FocusedId = state.GameScreen.HoveredId;
            state.Focusable.IsShown = true;
        }
    }

    private static void AddLine(
        Vector2 lineTopLeft,
        ReadOnlySpan<byte> utf8,
        UiTextStyle style,
        Vector4 color)
    {
        AddLine(
            lineTopLeft,
            utf8,
            style,
            1,
            color);
    }

    private static void AddLine(
        Vector2 lineTopLeft,
        ReadOnlySpan<byte> utf8,
        UiTextStyle style,
        float scale,
        Vector4 color)
    {
        var aboveText = (UiTextStyles.GetLineHeight(style) - UiTextStyles.GetHeight(style)) * scale / 2;
        Ui.AddText(
            lineTopLeft + new Vector2(0, aboveText),
            utf8,
            style,
            scale,
            color);
    }
}
