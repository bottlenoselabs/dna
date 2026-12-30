// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    internal const int MaximumKindCount = 16;

    private const int OtherKind = 0;
    private const float KindSquareSize = 10;

    public static void SetBlockKind(StringSpan block, StringSpan kind)
    {
        if (!Profiler.IsEnabled || !Ui.IsInitialized)
        {
            return;
        }

        ref var kinds = ref Ui.State.Kinds;
        if (!kinds.Numbers.IsAlive)
        {
            kinds.Numbers = HashMapBounded.Create<StringInline, int>(Memory.Allocator, Profiler.MaximumBlockCount);
        }

        var name = new StringInline(block);
        if (kinds.Numbers.IsFull && !kinds.Numbers.ContainsKey(name))
        {
            Checks.Fail("DevUi.SetBlockKind was called for more than {0} blocks, as many as the profiler keeps."u8, Profiler.MaximumBlockCount);
            return;
        }

        _ = kinds.Numbers.Set(name, FindOrAddKind(ref kinds, new StringInline(kind)));
    }

    internal static void DestroyKinds(ref DevUiKinds kinds)
    {
        kinds.Numbers.Destroy();
        kinds = default;
    }

    private static int FindOrAddKind(ref DevUiKinds kinds, in StringInline kind)
    {
        for (var index = 0; index < kinds.Names.Count; index++)
        {
            if (kinds.Names[index] == kind)
            {
                return index + 1;
            }
        }

        if (kinds.Names.Count == MaximumKindCount)
        {
            return OtherKind;
        }

        _ = kinds.Names.Add(kind);
        return kinds.Names.Count;
    }

    private static Vector4 GetBlockColor(in StringInline block)
    {
        ref var kinds = ref Ui.State.Kinds;
        if (kinds.Names.Count == 0 || !kinds.Numbers.TryGetValue(block, out var number))
        {
            return DevUiColors.BlockOther;
        }

        return GetKindColor(number);
    }

    private static bool TryGetKind(in StringInline block, out StringInline kind)
    {
        ref var kinds = ref Ui.State.Kinds;
        kind = default;
        if (kinds.Names.Count == 0 || !kinds.Numbers.TryGetValue(block, out var number) || number == OtherKind)
        {
            return false;
        }

        kind = kinds.Names[number - 1];
        return true;
    }

    private static Vector4 GetKindColor(int number)
    {
        return number switch
        {
            1 => DevUiColors.Block1,
            2 => DevUiColors.Block2,
            3 => DevUiColors.Block3,
            4 => DevUiColors.Block4,
            5 => DevUiColors.Block5,
            6 => DevUiColors.Block6,
            7 => DevUiColors.Block7,
            8 => DevUiColors.Block8,
            9 => DevUiColors.Block9,
            10 => DevUiColors.Block10,
            11 => DevUiColors.Block11,
            12 => DevUiColors.Block12,
            13 => DevUiColors.Block13,
            14 => DevUiColors.Block14,
            15 => DevUiColors.Block15,
            16 => DevUiColors.Block16,
            _ => DevUiColors.BlockOther
        };
    }

    private static float GetLegendHeight(float width)
    {
        ref var kinds = ref Ui.State.Kinds;
        if (kinds.Names.Count == 0)
        {
            return 0;
        }

        var cursor = Vector2.Zero;
        for (var index = 0; index < kinds.Names.Count; index++)
        {
            _ = PlaceInLegend(ref cursor, kinds.Names[index], width);
        }

        _ = PlaceInLegend(ref cursor, "Other"u8, width);
        return cursor.Y + UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 2);
    }

    private static void AddLegend(in DevUiTimelineLayout layout)
    {
        if (layout.LegendHeight == 0)
        {
            return;
        }

        ref var kinds = ref Ui.State.Kinds;
        var bottomRight = layout.Window.Position + layout.Window.Size;
        var position = new Vector2(layout.Window.Position.X, bottomRight.Y - layout.HintsHeight - layout.LegendHeight);
        AddRowLine(layout, position.Y);
        var topLeft = position + new Vector2(UiSizes.Space2, UiSizes.Space1);
        var cursor = Vector2.Zero;
        for (var index = 0; index < kinds.Names.Count; index++)
        {
            var place = PlaceInLegend(ref cursor, kinds.Names[index], layout.Window.Size.X);
            AddKind(topLeft + place, kinds.Names[index], GetKindColor(index + 1));
        }

        var last = PlaceInLegend(ref cursor, "Other"u8, layout.Window.Size.X);
        AddKind(topLeft + last, "Other"u8, DevUiColors.BlockOther);
    }

    private static Vector2 PlaceInLegend(
        ref Vector2 cursor,
        StringSpan kind,
        float width)
    {
        var size = KindSquareSize + UiSizes.Space1 + Ui.MeasureText(kind).X;
        if (cursor.X > 0 && cursor.X + size > width - (UiSizes.Space2 * 2))
        {
            cursor = new Vector2(0, cursor.Y + UiTextStyles.LabelLineHeight + UiSizes.Space1);
        }

        var place = cursor;
        cursor.X += size + UiSizes.Space3;
        return place;
    }

    private static void AddKind(
        Vector2 position,
        StringSpan kind,
        Vector4 color)
    {
        var square = new UiRectangle
        {
            Position = position + new Vector2(0, (UiTextStyles.LabelLineHeight - KindSquareSize) / 2),
            Size = new Vector2(KindSquareSize)
        };
        var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(UiSizes.RadiusSmall) };
        Ui.AddRectangle(square, color, options);

        var textTop = (UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2;
        var textPosition = position + new Vector2(KindSquareSize + UiSizes.Space1, textTop);
        Ui.AddText(textPosition, kind, Ui.Colors.TextMuted);
    }
}
