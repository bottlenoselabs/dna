// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Ui
{
    public const int DefaultMaximumQuadCount = 8192;
    public const int DefaultMaximumStateCount = 4096;

    internal const int MaximumShapeRunCount = 128;
    internal const int MaximumClipDepth = 32;

    private const int LargestMaximumStateCount = 1_000_000;

    private static UiState* _state;

    public static bool IsInitialized => State.Shapes.Capacity > 0;

    public static int MaximumQuadCount => IsInitialized ? State.Shapes.Capacity : 0;

    public static int MaximumStateCount => IsInitialized ? State.WidgetStates.Capacity : 0;

    public static Vector2 Size => State.ScreenSize / State.Scale;

    public static float Scale => State.Scale;

    public static ref UiSettings Settings => ref State.Settings;

    public static ref UiState State
    {
        get
        {
            unsafe
            {
                if (_state == null)
                {
                    _state = FindState();
                }

                return ref *_state;
            }
        }
    }

    public static bool IsInLayer => State.LayerIndex >= 0;

    public static GpuViewport FreeArea
    {
        get => State.FreeArea;
        set => State.FreeArea = value;
    }

    public static ref readonly UiSettings FrameSettings => ref State.FrameSettings;

    public static ref readonly UiColorSettings Colors => ref State.FrameSettings.Colors;

    public static Result Initialize(GpuPixelFormat colorFormat)
    {
        return Initialize(colorFormat, default);
    }

    public static Result Initialize(GpuPixelFormat colorFormat, in UiOptions options)
    {
        var maximumQuadCount = options.MaximumQuadCount == 0 ? DefaultMaximumQuadCount : options.MaximumQuadCount;
        if (maximumQuadCount is < 1 or > ShapeBatch.LargestMaximumCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "The Ui can have from 1 to {0} shapes in a frame, and {1} were asked for."u8, ShapeBatch.LargestMaximumCount, maximumQuadCount);
        }

        var maximumStateCount = options.MaximumStateCount == 0 ? DefaultMaximumStateCount : options.MaximumStateCount;
        if (maximumStateCount is < 1 or > LargestMaximumStateCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "The Ui can keep the state of 1 to {0} widgets, and {1} were asked for."u8, LargestMaximumStateCount, maximumStateCount);
        }

        ref var state = ref State;
        var font = UiFont.Load();
        if (font.IsError)
        {
            return font.Error;
        }

        var icons = UiIconAtlas.Load("Dna/Ui/Ui.icons"u8);
        if (icons.IsError)
        {
            UiFont.Unload();
            return icons.Error;
        }

        var sampler = Gpu.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Linear });
        if (sampler.IsError)
        {
            UiIconAtlas.Unload();
            UiFont.Unload();
            return sampler.Error;
        }

        var shapeOptions = new ShapeBatchOptions
        {
            ColorFormat = colorFormat,
            IsMultisampled = options.IsMultisampled,
            MaximumShapeCount = maximumQuadCount
        };
        var shapes = ShapeBatch.CreateForUi(shapeOptions);
        if (shapes.IsError)
        {
            sampler.Value.Destroy();
            UiIconAtlas.Unload();
            UiFont.Unload();
            return shapes.Error;
        }

        state.Shapes = shapes.Value;
        state.Sampler = sampler.Value;
        state.ConvertsToLinear = GpuPixelFormatFunctions.TakesLinearColors(colorFormat);
        state.FrameCount = 0;
        state.IsFullLogged = false;
        InitializeInput();
        InitializeLayers();
        InitializeWidgetStates(maximumStateCount);
        return Result.Success;
    }

    public static void Shutdown()
    {
        ref var state = ref State;
        if (!IsInitialized)
        {
            return;
        }

        ShutdownWidgetStates();
        state.Ids = default;
        state.Layers = default;
        state.Shapes.Destroy();
        state.Sampler.Destroy();
        UiIconAtlas.Unload();
        UiFont.Unload();
        state.ShapeRuns = default;
        state.Sampler = default;
        state.Clips = default;
    }

    public static void BeginFrame(
        int width,
        int height,
        int scale,
        TimeSpan elapsedTime)
    {
        ref var state = ref State;
        state.FrameSettings = state.Settings;
        state.ScreenSize = new Vector2(width, height);
        state.Scale = Math.Max(1, scale);
        state.Time += elapsedTime;
        state.ElapsedTime = elapsedTime;
        RepeatGamepadKey(ref state);
        state.FrameCount++;
        state.Shapes.Clear();
        state.ShapeRuns.Clear();
        state.Clips.Clear();
        BeginTyping(ref state);
        BeginInput();
        BeginLayers(ref state);
        state.FreeArea = new GpuViewport { Size = state.ScreenSize };
        StartShapeRun(-1);
    }

    public static void AddRectangle(in UiRectangle rectangle, Color color)
    {
        AddRectangle(rectangle, color, default);
    }

    public static void AddRectangle(
        in UiRectangle rectangle,
        Color color,
        in UiRectangleOptions options)
    {
        ref var state = ref State;
        var topLeft = rectangle.Position * state.Scale;
        ref var shape = ref AddShape(
            ref state,
            topLeft,
            topLeft + (rectangle.Size * state.Scale),
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        var corners = options.Corners;
        shape.CornerRadii = new Vector4(corners.TopLeft, corners.TopRight, corners.BottomRight, corners.BottomLeft) * state.Scale;
        shape.Color = color;
        shape.BorderColor = options.BorderColor;
        shape.BorderWidth = options.BorderWidth * state.Scale;
    }

    public static void AddIcon(
        in UiRectangle rectangle,
        UiIcon icon,
        Color color)
    {
        ref var state = ref State;
        if (icon == UiIcon.None)
        {
            return;
        }

        if ((int)icon > state.Icons.IconCount)
        {
            Checks.Fail("The icon {0} isn't one of the {1} that were cooked, so cook the assets again."u8, (int)icon, state.Icons.IconCount);
            return;
        }

        ref readonly var icons = ref state.Icons;
        var cellTopLeft = new Vector2((int)icon % icons.ColumnCount, (int)icon / icons.ColumnCount) * icons.CellSize;
        var cellBottomRight = cellTopLeft + new Vector2(icons.CellSize);
        AddSymbol(
            ref state,
            rectangle.Position * state.Scale,
            rectangle.Size * state.Scale,
            icons.Atlas,
            new Vector4(cellTopLeft, cellBottomRight.X, cellBottomRight.Y),
            color);
    }

    public static void AddImage(in UiRectangle rectangle, GpuTexture image)
    {
        ref var state = ref State;
        var topLeft = rectangle.Position * state.Scale;
        ref var shape = ref AddShape(
            ref state,
            topLeft,
            topLeft + (rectangle.Size * state.Scale),
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        shape.Image = image.GpuId;
        shape.Kind = ShapeKind.Image;
    }

    public static void AddText(
        Vector2 position,
        StringSpan utf8,
        Color color)
    {
        AddText(
            position,
            utf8,
            UiTextStyle.Label,
            color);
    }

    public static void AddText(
        Vector2 position,
        StringSpan utf8,
        UiTextStyle style,
        Color color)
    {
        AddText(
            position,
            utf8,
            style,
            1,
            color);
    }

    public static void AddText(
        Vector2 position,
        StringSpan utf8,
        UiTextStyle style,
        float scale,
        Color color)
    {
        ref var state = ref State;
        ref var font = ref state.Font;
        if (!font.CodePoints.IsAlive)
        {
            return;
        }

        ref readonly var textStyle = ref font.Styles[(int)style];
        ref readonly var face = ref font.Faces[textStyle.Face];
        var pixelsPerUnit = scale * state.Scale;
        var lineStart = position * state.Scale;
        var pen = lineStart;
        var remaining = utf8.AsUtf8();
        while (!remaining.IsEmpty)
        {
            var codePoint = Utf8.ReadCodePoint(remaining, out var length);
            remaining = remaining[length..];
            if (codePoint == '\n')
            {
                lineStart.Y += textStyle.LineHeight * pixelsPerUnit;
                pen = lineStart;
                continue;
            }

            var index = UiFont.GetGlyph(ref font, face, UiFont.GetShownCodePoint(style, codePoint));
            ref readonly var glyph = ref font.Glyphs[textStyle.FirstGlyph + index];
            if (glyph.Size.X > 0)
            {
                AddSymbol(
                    ref state,
                    pen + (glyph.TopLeft * pixelsPerUnit),
                    glyph.Size * pixelsPerUnit,
                    font.Atlas,
                    font.Cells[face.FirstGlyph + index],
                    color);
            }

            pen.X += glyph.Advance * pixelsPerUnit;
        }
    }

    public static Vector2 MeasureText(StringSpan utf8)
    {
        return MeasureText(utf8, UiTextStyle.Label);
    }

    public static Vector2 MeasureText(StringSpan utf8, UiTextStyle style)
    {
        var width = UiFont.MeasureWidth(utf8, style, out var lineCount);
        if (lineCount == 0)
        {
            return Vector2.Zero;
        }

        var height = ((lineCount - 1) * UiTextStyles.GetLineHeight(style)) + UiTextStyles.GetHeight(style);
        return new Vector2(width, height);
    }

    internal static float GetTargetOpacity(float opacity)
    {
        var shareSeen = 1 - opacity;
        var linearShareSeen = shareSeen * shareSeen;
        return 1 - (State.ConvertsToLinear ? linearShareSeen : shareSeen);
    }

    public static void PushClip(in UiRectangle rectangle)
    {
        ref var state = ref State;
        var clip = state.Clips.IsEmpty ? rectangle : Intersect(rectangle, state.Clips[^1]);
        AddClip(clip);
    }

    public static void PopClip()
    {
        ref var state = ref State;
        if (state.Clips.IsEmpty)
        {
            Checks.Fail("Ui.PopClip was called more times than Ui.PushClip."u8);
            return;
        }

        state.Clips.RemoveAt(state.Clips.Count - 1);
    }

    public static bool IsInClip(in UiRectangle rectangle)
    {
        ref var state = ref State;
        if (state.Clips.IsEmpty)
        {
            return true;
        }

        var visible = Intersect(rectangle, state.Clips[^1]);
        return visible.Size.X > 0 && visible.Size.Y > 0;
    }

    public static void AddColorSquare(
        in UiRectangle rectangle,
        float hue,
        float inset)
    {
        AddGradient(
            rectangle,
            ShapeKind.ColorSquare,
            hue,
            inset);
    }

    public static void AddHueStrip(in UiRectangle rectangle, float inset)
    {
        AddGradient(
            rectangle,
            ShapeKind.HueStrip,
            0,
            inset);
    }

    public static void AddCenteredIcon(
        in UiRectangle box,
        UiIcon icon,
        float size,
        Color color)
    {
        var centered = new UiRectangle
        {
            Position = box.Position + ((box.Size - new Vector2(size)) / 2),
            Size = new Vector2(size)
        };
        AddIcon(centered, icon, color);
    }

    public static int CountBytesThatFit(
        StringSpan utf8,
        UiTextStyle style,
        float width,
        out float fittingWidth)
    {
        return UiFont.CountBytesThatFit(
            utf8,
            style,
            width,
            out fittingWidth);
    }

    public static void Draw(GpuCommands commands)
    {
        CreateFrameDrawer(commands.MemoryGpu).Draw(commands);
    }

    public static UiFrameDrawer CreateFrameDrawer(MemoryAllocatorLinearGpu memory)
    {
        ref var state = ref State;
        var order = default(ArrayBoundedInline<ShapeRun, UiShapeOrder>);
        AddRuns(ref order, -1);
        AddLayerRuns(ref order);
        var pixelsToClip = Matrix4x4.CreateScale(2 / state.ScreenSize.X, -2 / state.ScreenSize.Y, 1) * Matrix4x4.CreateTranslation(-1, 1, 0);
        return new UiFrameDrawer
        {
            Shapes = state.Shapes.CreateDraw(
                memory,
                pixelsToClip,
                state.ScreenSize,
                state.Sampler.GpuId,
                order.AsSpan())
        };
    }

    public static void AddShadow(in UiRectangle caster)
    {
        ref var state = ref State;
        var topLeft = (caster.Position + new Vector2(0, UiShadow.OffsetY)) * state.Scale;
        var bottomRight = topLeft + (caster.Size * state.Scale);
        ref var shape = ref AddShape(
            ref state,
            topLeft,
            bottomRight,
            UiShadow.Reach * state.Scale,
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        shape.Deviation = UiShadow.Deviation * state.Scale;
        shape.Color = UiShadow.Color;
        shape.Kind = ShapeKind.Shadow;
    }

    private static void AddSymbol(
        ref UiState state,
        Vector2 topLeft,
        Vector2 size,
        in UiAtlasState atlas,
        in Vector4 texels,
        Color color)
    {
        ref var shape = ref AddShape(
            ref state,
            topLeft,
            topLeft + size,
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        var pixelsPerTexel = size.X / (texels.Z - texels.X);
        shape.Color = color;
        shape.KindValues = UiAtlas.GetCell(atlas, texels);
        shape.Image = atlas.Texture.GpuId;
        shape.DistanceRange = atlas.DistanceRange * pixelsPerTexel;
        shape.Kind = ShapeKind.Symbol;
    }

    private static void AddGradient(
        in UiRectangle rectangle,
        ShapeKind kind,
        float hue,
        float inset)
    {
        ref var state = ref State;
        var topLeft = rectangle.Position * state.Scale;
        ref var shape = ref AddShape(
            ref state,
            topLeft,
            topLeft + (rectangle.Size * state.Scale),
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        shape.CornerRadii = new Vector4(state.FrameSettings.RadiusSmall * state.Scale);
        shape.Hue = hue;
        shape.BorderWidth = inset * state.Scale;
        shape.Kind = kind;
    }

    private static ref Shape AddShape(
        ref UiState state,
        Vector2 topLeft,
        Vector2 bottomRight,
        out bool isAdded)
    {
        return ref AddShape(
            ref state,
            topLeft,
            bottomRight,
            0,
            out isAdded);
    }

    private static ref Shape AddShape(
        ref UiState state,
        Vector2 topLeft,
        Vector2 bottomRight,
        float reach,
        out bool isAdded)
    {
        var clipMinimum = Shape.LowestClip;
        var clipMaximum = Shape.HighestClip;
        if (!state.Clips.IsEmpty)
        {
            ref readonly var clip = ref state.Clips[^1];
            clipMinimum = clip.Position * state.Scale;
            clipMaximum = clipMinimum + (clip.Size * state.Scale);
        }

        isAdded = false;
        var visibleTopLeft = Vector2.Max(topLeft - new Vector2(reach), clipMinimum);
        var visibleBottomRight = Vector2.Min(bottomRight + new Vector2(reach), clipMaximum);
        if (visibleTopLeft.X >= visibleBottomRight.X || visibleTopLeft.Y >= visibleBottomRight.Y)
        {
            return ref Unsafe.NullRef<Shape>();
        }

        if (state.Shapes.IsFull)
        {
            if (!state.IsFullLogged)
            {
                state.IsFullLogged = true;
                Log.Warning("The Ui has {0} shapes in a frame, as many as it was initialized for, so it leaves out the rest: give Ui.Initialize a larger count."u8, state.Shapes.Capacity);
            }

            return ref Unsafe.NullRef<Shape>();
        }

        var shape = new Shape
        {
            Center = (topLeft + bottomRight) / 2,
            HalfSize = (bottomRight - topLeft) / 2,
            ClipMinimum = clipMinimum,
            ClipMaximum = clipMaximum,
            Right = Vector2.UnitX
        };
        isAdded = true;
        return ref state.Shapes.AddShape(shape);
    }

    public static void AddClip(in UiRectangle clip)
    {
        if (!State.Clips.Add(clip))
        {
            Checks.Fail("Ui.PushClip was called {0} times without Ui.PopClip, more than it can hold."u8, MaximumClipDepth);
        }
    }

    internal static void StartShapeRun(int layerIndex)
    {
        ref var state = ref State;
        var run = new UiShapeRun
        {
            LayerIndex = layerIndex,
            ShapeStart = state.Shapes.Count
        };
        if (!state.ShapeRuns.Add(run))
        {
            Checks.Fail("The Ui began and ended layers {0} times in a frame, more than it can hold."u8, MaximumShapeRunCount);
        }
    }

    private static void AddRuns(ref ArrayBoundedInline<ShapeRun, UiShapeOrder> order, int layerIndex)
    {
        ref var state = ref State;
        var runs = state.ShapeRuns.AsSpan();
        for (var i = 0; i < runs.Length; i++)
        {
            if (runs[i].LayerIndex != layerIndex)
            {
                continue;
            }

            var end = i + 1 < runs.Length ? runs[i + 1].ShapeStart : state.Shapes.Count;
            var run = new ShapeRun
            {
                Start = runs[i].ShapeStart,
                Count = end - runs[i].ShapeStart
            };
            _ = order.Add(run);
        }
    }

    private static UiState* FindState()
    {
        var state = Memory.GetSharedState<UiState>("Ui"u8, out var isNew);
        if (isNew)
        {
            unsafe
            {
                state->Settings = UiSettings.CreateDefault();
                state->FrameSettings = state->Settings;
                state->Scale = 1;
                state->LayerIndex = -1;
            }
        }

        return state;
    }

    private static UiRectangle Intersect(in UiRectangle first, in UiRectangle second)
    {
        var topLeft = Vector2.Max(first.Position, second.Position);
        var bottomRight = Vector2.Min(first.Position + first.Size, second.Position + second.Size);
        return new UiRectangle
        {
            Position = topLeft,
            Size = Vector2.Max(Vector2.Zero, bottomRight - topLeft)
        };
    }

    public static bool Contains(in UiRectangle rectangle, Vector2 point)
    {
        var bottomRight = rectangle.Position + rectangle.Size;
        return point.X >= rectangle.Position.X && point.Y >= rectangle.Position.Y && point.X < bottomRight.X && point.Y < bottomRight.Y;
    }
}
