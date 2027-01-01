// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const float NearlyFullShare = 0.9f;
    private const float BudgetNameWidth = 160;
    private const float BudgetUsedWidth = 176;
    private const float BudgetSizeWidth = 80;
    private const float SmallestBudgetBarWidth = 80;
    private const float BudgetBarHeight = 8;
    private const float BudgetPeakWidth = 2;
    private const float BudgetPeakHeight = 12;
    private const float BudgetInfoHeight = UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 2);

    private static void HandleMemoryBudgetsKey(ref DevUiMemoryBudgets view, Key key)
    {
        var lastRow = Math.Max(Memory.Budgets.Length - 1, 0);
        switch (key)
        {
            case Key.UpArrow:
                view.SelectedRow = Math.Max(view.SelectedRow - 1, 0);
                break;
            case Key.DownArrow:
                view.SelectedRow = Math.Min(view.SelectedRow + 1, lastRow);
                break;
        }
    }

    private static void HandleMemoryBudgetsPress(ref DevUiMemoryBudgets view, in InputEvent inputEvent)
    {
        Ui.NotePress(ref Ui.State, inputEvent.MouseButton, true);
        var position = (inputEvent.MousePosition + new Vector2(HalfAPixel)) / Ui.Scale;
        if (inputEvent.MouseButton != MouseButton.Left || !Ui.Contains(view.Table, position))
        {
            return;
        }

        var row = view.FirstShownRow + (int)((position.Y - view.Table.Position.Y) / UiSizes.RowHeight);
        if (row < view.EndShownRow)
        {
            view.SelectedRow = row;
        }
    }

    private static void ShowMemoryBudgets(ref UiState state, in GpuViewport gameArea)
    {
        ref var view = ref State.MemoryBudgets;
        ReadMemoryBudgets(ref view, state.Time);

        var isFocused = State.IsViewFocused;
        var window = GetSafeWindow(gameArea);
        var room = window.Size.Y - HeaderHeight - (UiSizes.RowHeight * 2);
        var hintsHeight = TakeRoom(ref room, isFocused ? HintsHeight : 0);
        var hasNotice = State.MemorySnapshots.Notice != DevUiMemorySnapshotNotice.None;
        view.NoticeHeight = TakeRoom(ref room, hasNotice ? NoticeHeight : 0);
        var infoHeight = TakeRoom(ref room, isFocused ? BudgetInfoHeight : 0);
        var tableTop = HeaderHeight + view.NoticeHeight + UiSizes.RowHeight;
        view.Table = new UiRectangle
        {
            Position = window.Position + new Vector2(0, tableTop),
            Size = new Vector2(window.Size.X, Math.Max(window.Size.Y - tableTop - infoHeight - hintsHeight, 0))
        };
        ScrollToSelectedBudget(ref view);

        AddMemoryBudgetsSurfaces(window, view.Table);
        Ui.PushClip(window);
        AddMemoryBudgetsHeader(ref state, window, view);
        AddMemoryBudgetsRows(ref state, view);
        var footerTop = view.Table.Position.Y + view.Table.Size.Y;
        if (infoHeight > 0)
        {
            AddSelectedBudget(ref state, window, footerTop, view.Rows[view.SelectedRow]);
        }

        if (hintsHeight > 0)
        {
            var hintsTop = footerTop + infoHeight;
            var position = new Vector2(window.Position.X + UiSizes.Space2, hintsTop + UiSizes.Space1);
            AddRowLine(window, hintsTop);
            PushRowClip(window, hintsTop, hintsHeight);
            AddHint(
                ref position,
                "↑↓"u8,
                "D-pad"u8,
                "Budget"u8);
            AddSnapshotHint(ref position);
            AddViewHints(ref position);
            Ui.PopClip();
        }

        Ui.PopClip();
        AddOutline(window, isFocused);
    }

    private static void ReadMemoryBudgets(ref DevUiMemoryBudgets view, TimeSpan time)
    {
        if (view.ReadAt != TimeSpan.Zero && time - view.ReadAt < TimePerFrameShown)
        {
            return;
        }

        view.ReadAt = time;
        var budgets = Memory.Budgets;
        for (var i = 0; i < budgets.Length; i++)
        {
            ref readonly var budget = ref budgets[i];
            ref var row = ref view.Rows[i];
            row.Name = budget.Name;
            row.IsUnmeasured = IsUnmeasured(budget);
            row.Used = budget.Allocated;
            row.Limit = budget.Limit;
            row.Peak = budget.Peak;
        }
    }

    private static void ScrollToSelectedBudget(ref DevUiMemoryBudgets view)
    {
        var shownRowCount = Math.Max((int)(view.Table.Size.Y / UiSizes.RowHeight), 1);
        var firstWithTheSelected = Math.Max(view.SelectedRow - shownRowCount + 1, 0);
        view.FirstShownRow = Math.Clamp(view.FirstShownRow, firstWithTheSelected, view.SelectedRow);
        view.EndShownRow = Math.Min(view.FirstShownRow + shownRowCount, Memory.Budgets.Length);
    }

    private static void AddMemoryBudgetsSurfaces(in UiRectangle window, in UiRectangle table)
    {
        var bottomRight = window.Position + window.Size;
        var tableBottomRight = table.Position + table.Size;
        var headerBottom = window.Position.Y + HeaderHeight;
        var hasFooter = tableBottomRight.Y < bottomRight.Y;
        AddSurface(
            window.Position,
            new Vector2(bottomRight.X, headerBottom),
            Ui.Colors.BackgroundRaised,
            UiCorners.CreateRoundTop(UiSizes.RadiusMedium));
        AddSurface(
            new Vector2(window.Position.X, headerBottom),
            new Vector2(bottomRight.X, table.Position.Y),
            Ui.Colors.BackgroundPanel,
            default);
        AddSurface(
            table.Position,
            tableBottomRight,
            Ui.Colors.BackgroundViewport,
            hasFooter ? default : UiCorners.CreateRoundBottom(UiSizes.RadiusMedium));
        if (hasFooter)
        {
            AddSurface(
                new Vector2(window.Position.X, tableBottomRight.Y),
                bottomRight,
                Ui.Colors.BackgroundPanel,
                UiCorners.CreateRoundBottom(UiSizes.RadiusMedium));
        }
    }

    private static void AddMemoryBudgetsHeader(
        ref UiState state,
        in UiRectangle window,
        in DevUiMemoryBudgets view)
    {
        var position = window.Position + new Vector2(UiSizes.Space2, (HeaderHeight - UiTextStyles.LabelHeight) / 2);
        AddRowLine(window, window.Position.Y + HeaderHeight);
        AddHeaderText(ref position, "Memory budgets"u8, UiTextStyle.LabelStrong, Ui.Colors.Text);
        AddPaused(ref position);
        var budgetCount = Memory.Budgets.Length;
        if (view.EndShownRow - view.FirstShownRow < budgetCount)
        {
            state.Text.Clear();
            _ = state.Text.AppendFormat(
                "{0} to {1} of {2}"u8,
                view.FirstShownRow + 1,
                view.EndShownRow,
                budgetCount);
            AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
        }

        if (view.NoticeHeight > 0)
        {
            AddSnapshotNotice(ref state, window, window.Position.Y + HeaderHeight);
        }

        var columnsTop = window.Position.Y + HeaderHeight + view.NoticeHeight;
        var textTop = columnsTop + MenuRowTextTop;
        var right = window.Position.X + window.Size.X - UiSizes.Space2;
        var color = Ui.Colors.TextMuted;
        AddRowLine(window, columnsTop + UiSizes.RowHeight);
        Ui.AddText(new Vector2(window.Position.X + UiSizes.Space2, textTop), "Budget"u8, color);
        AddTextBefore(new Vector2(GetUsedRight(right), textTop), "Used"u8, UiTextStyle.Label, color);
        AddTextBefore(new Vector2(GetLimitRight(right), textTop), "Limit"u8, UiTextStyle.Label, color);
        AddTextBefore(new Vector2(right, textTop), "Peak"u8, UiTextStyle.Label, color);
    }

    private static void AddMemoryBudgetsRows(ref UiState state, in DevUiMemoryBudgets view)
    {
        for (var row = view.FirstShownRow; row < view.EndShownRow; row++)
        {
            var rectangle = new UiRectangle
            {
                Position = view.Table.Position + new Vector2(0, (row - view.FirstShownRow) * UiSizes.RowHeight),
                Size = new Vector2(view.Table.Size.X, UiSizes.RowHeight)
            };
            var isSelected = State.IsViewFocused && row == view.SelectedRow;
            AddMemoryBudgetsRow(
                ref state,
                rectangle,
                view.Rows[row],
                isSelected);
        }
    }

    private static void AddMemoryBudgetsRow(
        ref UiState state,
        in UiRectangle rectangle,
        in DevUiMemoryRow row,
        bool isSelected)
    {
        if (isSelected)
        {
            Ui.AddRectangle(rectangle, Ui.Colors.Accent);
        }

        var left = rectangle.Position.X + UiSizes.Space2;
        var right = rectangle.Position.X + rectangle.Size.X - UiSizes.Space2;
        var textTop = rectangle.Position.Y + MenuRowTextTop;
        var barLeft = left + BudgetNameWidth + UiSizes.Space2;
        var barRight = GetUsedRight(right) - BudgetUsedWidth - UiSizes.Space2;
        var hasBar = barRight - barLeft >= SmallestBudgetBarWidth;
        var nameRoom = new UiRectangle
        {
            Position = new Vector2(left, rectangle.Position.Y),
            Size = new Vector2(Math.Max(hasBar ? BudgetNameWidth : barRight - left, 0), UiSizes.RowHeight)
        };
        var color = isSelected ? Ui.Colors.OnAccent : Ui.Colors.Text;
        Ui.PushClip(nameRoom);
        Ui.AddText(new Vector2(left, textTop), row.Name, color);
        Ui.PopClip();
        if (hasBar)
        {
            var barTop = rectangle.Position.Y + ((UiSizes.RowHeight - BudgetBarHeight) / 2);
            var track = new UiRectangle
            {
                Position = new Vector2(barLeft, barTop),
                Size = new Vector2(barRight - barLeft, BudgetBarHeight)
            };
            AddBudgetBar(track, row, isSelected);
        }

        state.Text.Clear();
        AppendUsed(ref state, row);
        _ = state.Text.Append(GetBudgetWarning(row));
        AddTextBefore(new Vector2(GetUsedRight(right), textTop), state.Text, UiTextStyle.Value, isSelected ? color : GetBudgetColor(row, color));
        state.Text.Clear();
        AppendBytes(ref state, row.Limit);
        AddTextBefore(new Vector2(GetLimitRight(right), textTop), state.Text, UiTextStyle.Value, color);
        if (!row.IsUnmeasured)
        {
            state.Text.Clear();
            AppendBytes(ref state, row.Peak);
            AddTextBefore(new Vector2(right, textTop), state.Text, UiTextStyle.Value, color);
        }
    }

    private static void AddBudgetBar(
        in UiRectangle track,
        in DevUiMemoryRow row,
        bool isSelected)
    {
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(UiSizes.RadiusSmall) };
        Ui.AddRectangle(track, isSelected ? Ui.Colors.BackgroundViewport : Ui.Colors.BackgroundRaised, options);

        var usedWidth = track.Size.X * Math.Min(GetBudgetShare(row, row.Used), 1);
        var used = track with { Size = new Vector2(usedWidth, BudgetBarHeight) };
        Ui.AddRectangle(used, GetBudgetColor(row, Ui.Colors.TextMuted), options);

        var peakOffset = new Vector2(track.Size.X * Math.Min(GetBudgetShare(row, row.Peak), 1), (BudgetBarHeight - BudgetPeakHeight) / 2);
        var peak = new UiRectangle
        {
            Position = track.Position + peakOffset,
            Size = new Vector2(BudgetPeakWidth, BudgetPeakHeight)
        };
        Ui.AddRectangle(peak, Ui.Colors.Text);
    }

    private static void AddSelectedBudget(
        ref UiState state,
        in UiRectangle window,
        float top,
        in DevUiMemoryRow row)
    {
        var textTop = top + ((BudgetInfoHeight - UiTextStyles.LabelHeight) / 2);
        var position = new Vector2(window.Position.X + UiSizes.Space2, textTop);
        AddRowLine(window, top);
        PushRowClip(window, top, BudgetInfoHeight);
        AddHeaderText(ref position, row.Name, UiTextStyle.Value, Ui.Colors.Text);

        state.Text.Clear();
        AppendUsed(ref state, row);
        if (!row.IsUnmeasured)
        {
            AppendOfLimit(ref state, row);
        }

        AddHeaderText(ref position, state.Text, UiTextStyle.Value, Ui.Colors.TextMuted);
        Ui.PopClip();
    }

    private static float GetLimitRight(float right)
    {
        return right - BudgetSizeWidth - UiSizes.Space2;
    }

    private static float GetUsedRight(float right)
    {
        return GetLimitRight(right) - BudgetSizeWidth - UiSizes.Space2;
    }

    private static float GetBudgetShare(in DevUiMemoryRow row, long bytes)
    {
        return (float)((double)bytes / Math.Max(row.Limit, 1));
    }

    private static StringSpan GetBudgetWarning(in DevUiMemoryRow row)
    {
        if (row.Used > row.Limit)
        {
            return ", over budget"u8;
        }

        return IsNearlyFull(row) ? ", nearly full"u8 : default;
    }

    private static Color GetBudgetColor(in DevUiMemoryRow row, Color usual)
    {
        if (row.Used > row.Limit)
        {
            return Ui.Colors.Error;
        }

        return IsNearlyFull(row) ? Ui.Colors.Warning : usual;
    }

    private static bool IsUnmeasured(in MemoryBudget budget)
    {
        return budget.IsMeasured && budget.Peak == 0;
    }

    private static bool IsNearlyFull(in DevUiMemoryRow row)
    {
        return GetBudgetShare(row, row.Used) >= NearlyFullShare;
    }

    private static void AddTextBefore(
        Vector2 topRight,
        StringSpan text,
        UiTextStyle style,
        Color color)
    {
        var topLeft = topRight - new Vector2(Ui.MeasureText(text, style).X, 0);
        Ui.AddText(topLeft, text, style, color);
    }

    private static void AppendOfLimit(ref UiState state, in DevUiMemoryRow row)
    {
        const float PercentPerBudget = 100;
        _ = state.Text.Append(" of "u8);
        AppendBytes(ref state, row.Limit);
        _ = state.Text.Append(" used, "u8);
        if (row.Limit > 0)
        {
            _ = state.Text.AppendFormat("{0:F0}%, "u8, GetBudgetShare(row, row.Used) * PercentPerBudget);
        }

        _ = state.Text.Append("peak "u8);
        AppendBytes(ref state, row.Peak);
    }

    private static void AppendUsed(ref UiState state, in DevUiMemoryRow row)
    {
        if (row.IsUnmeasured)
        {
            _ = state.Text.Append("not measured"u8);
            return;
        }

        AppendBytes(ref state, row.Used);
    }

    private static void AppendBytes(ref UiState state, long bytes)
    {
        const long Kilobyte = 1024;
        const long Gigabyte = 1024 * MemoryOptions.Megabyte;
        const double SmallestWithoutATenth = 100;
        if (bytes < Kilobyte)
        {
            _ = state.Text.AppendFormat("{0} B"u8, bytes);
            return;
        }

        if (bytes >= Gigabyte)
        {
            _ = state.Text.AppendFormat("{0:F2} GB"u8, (double)bytes / Gigabyte);
            return;
        }

        var isInMegabytes = bytes >= MemoryOptions.Megabyte;
        var size = (double)bytes / (isInMegabytes ? MemoryOptions.Megabyte : Kilobyte);
        _ = size < SmallestWithoutATenth ? state.Text.AppendFormat("{0:F1}"u8, size) : state.Text.AppendFormat("{0:F0}"u8, size);
        _ = state.Text.Append(isInMegabytes ? " MB"u8 : " KB"u8);
    }
}
