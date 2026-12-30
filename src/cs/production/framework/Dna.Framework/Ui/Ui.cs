// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers;
using System.Text;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Ui
{
    public const int DefaultMaximumQuadCount = 8192;
    public const int DefaultMaximumStateCount = 4096;

    internal const int MaximumQuadRunCount = 128;
    internal const int MaximumClipDepth = 32;

    private const int VerticesPerQuad = 6;
    private const int QuadSize = 104;
    private const int LargestMaximumQuadCount = int.MaxValue / QuadSize;
    private const int LargestMaximumStateCount = 1_000_000;
    private const long ArgumentsSize = 256;
    private const long GlyphCellsOffset = GpuDevice.FramesInFlight * ArgumentsSize;
    private const long QuadsOffset = GlyphCellsOffset + UiFont.CellsSize;

    private static UiState* _state;

    public static bool IsInitialized => State.Quads.IsAlive;

    public static int MaximumQuadCount => IsInitialized ? State.Quads.Capacity : 0;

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

    public static Result Initialize(GpuFormat colorFormat)
    {
        return Initialize(colorFormat, default);
    }

    public static Result Initialize(GpuFormat colorFormat, in UiOptions options)
    {
        var maximumQuadCount = options.MaximumQuadCount == 0 ? DefaultMaximumQuadCount : options.MaximumQuadCount;
        if (maximumQuadCount is < 1 or > LargestMaximumQuadCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "The Ui can have from 1 to {0} shapes in a frame, and {1} were asked for."u8, LargestMaximumQuadCount, maximumQuadCount);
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

        var sampler = GpuDevice.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Linear });
        if (sampler.IsError)
        {
            UiIconAtlas.Unload();
            UiFont.Unload();
            return sampler.Error;
        }

        var quadsSize = (long)maximumQuadCount * QuadSize;
        var heap = GpuDevice.CreateHeap(QuadsOffset + (GpuDevice.FramesInFlight * quadsSize));
        if (heap.IsError)
        {
            sampler.Value.Destroy();
            UiIconAtlas.Unload();
            UiFont.Unload();
            return heap.Error;
        }

        var shader = GpuShader.ReadFromFile("Dna/Ui/Ui.shader"u8);
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = colorFormat,
            Blend = GpuBlend.Alpha
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();
        if (pipeline.IsError)
        {
            heap.Value.Destroy();
            sampler.Value.Destroy();
            UiIconAtlas.Unload();
            UiFont.Unload();
            return pipeline.Error;
        }

        state.Heap = heap.Value;
        state.Pipeline = pipeline.Value;
        state.Sampler = sampler.Value;
        UiFont.Cells.CopyTo(state.Heap.GetSpan<Vector4>(GlyphCellsOffset, UiFont.MaximumCellCount));

        state.Quads = ArrayBounded.Create<UiQuad>(Memory.Allocator, maximumQuadCount);
        state.ConvertsToLinear = colorFormat is GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Srgb;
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

        DevUi.SwitchTimeline(ref state.Timeline, false);
        DevUi.DestroyKinds(ref state.Kinds);
        ShutdownWidgetStates();
        state.Ids = default;
        state.Layers = default;
        state.Quads.Destroy();
        UiIconAtlas.Unload();
        UiFont.Unload();
        state.Sampler.Destroy();
        state.Pipeline.Destroy();
        state.Heap.Destroy();
        state.QuadRuns = default;
        state.Quads = default;
        state.Clips = default;
        state.Sampler = default;
        state.Pipeline = default;
        state.Heap = default;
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
        state.FrameCount++;
        state.Quads.Clear();
        state.QuadRuns.Clear();
        state.Clips.Clear();
        GameUi.KeepFullScreen(ref state);
        BeginTyping(ref state);
        BeginInput();
        BeginLayers(ref state);
        state.FreeArea = new GpuViewport { Size = state.ScreenSize };
        StartQuadRun(-1);
    }

    public static void AddRectangle(in UiRectangle rectangle, Vector4 color)
    {
        AddRectangle(rectangle, color, default);
    }

    public static void AddRectangle(
        in UiRectangle rectangle,
        Vector4 color,
        in UiRectangleOptions options)
    {
        ref var state = ref State;
        var topLeft = rectangle.Position * state.Scale;
        ref var quad = ref AddQuad(
            ref state,
            topLeft,
            topLeft + (rectangle.Size * state.Scale),
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        var corners = options.Corners;
        quad.CornerRadii = new Vector4(corners.TopLeft, corners.TopRight, corners.BottomRight, corners.BottomLeft) * state.Scale;
        quad.Color = color;
        quad.BorderColor = options.BorderColor;
        quad.BorderWidth = options.BorderWidth * state.Scale;
        quad.Kind = UiQuadKind.Rectangle;
    }

    public static void AddIcon(
        in UiRectangle rectangle,
        UiIcon icon,
        Vector4 color)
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

        var topLeft = rectangle.Position * state.Scale;
        ref var quad = ref AddQuad(
            ref state,
            topLeft,
            topLeft + (rectangle.Size * state.Scale),
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        quad.Color = color;
        quad.Index = (uint)icon;
        quad.Kind = UiQuadKind.Icon;
    }

    public static void AddImage(in UiRectangle rectangle, GpuTexture image)
    {
        ref var state = ref State;
        var topLeft = rectangle.Position * state.Scale;
        ref var quad = ref AddQuad(
            ref state,
            topLeft,
            topLeft + (rectangle.Size * state.Scale),
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        quad.Image = image.GpuId;
        quad.Kind = UiQuadKind.Image;
    }

    public static void AddText(
        Vector2 position,
        StringSpan utf8,
        Vector4 color)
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
        Vector4 color)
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
        Vector4 color)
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
        while (!remaining.IsEmpty && Rune.DecodeFromUtf8(remaining, out var rune, out var length) == OperationStatus.Done)
        {
            remaining = remaining[length..];
            if (rune.Value == '\n')
            {
                lineStart.Y += textStyle.LineHeight * pixelsPerUnit;
                pen = lineStart;
                continue;
            }

            var index = UiFont.GetGlyph(ref font, face, UiFont.GetShownRune(style, rune));
            ref readonly var glyph = ref font.Glyphs[textStyle.FirstGlyph + index];
            if (glyph.Size.X > 0)
            {
                var topLeft = pen + (glyph.TopLeft * pixelsPerUnit);
                ref var quad = ref AddQuad(
                    ref state,
                    topLeft,
                    topLeft + (glyph.Size * pixelsPerUnit),
                    out var isAdded);
                if (isAdded)
                {
                    quad.Color = color;
                    quad.Index = (uint)(face.FirstGlyph + index);
                }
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
            UiQuadKind.ColorSquare,
            hue,
            inset);
    }

    public static void AddHueStrip(in UiRectangle rectangle, float inset)
    {
        AddGradient(
            rectangle,
            UiQuadKind.HueStrip,
            0,
            inset);
    }

    public static void AddCenteredIcon(
        in UiRectangle box,
        UiIcon icon,
        float size,
        Vector4 color)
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
        ref var state = ref State;
        if (state.Quads.IsEmpty)
        {
            return;
        }

        var slot = state.FrameCount % GpuDevice.FramesInFlight;
        var quadsSize = (long)state.Quads.Capacity * QuadSize;
        var quadsOffset = QuadsOffset + (slot * quadsSize);
        var destination = state.Heap.GetSpan<UiQuad>(quadsOffset, state.Quads.Capacity);
        var count = CopyQuadRuns(
            destination,
            0,
            -1);
        count = CopyLayerQuads(destination, count);
        var argumentsOffset = slot * ArgumentsSize;
        state.Heap.Get<UiArguments>(argumentsOffset) = new UiArguments
        {
            ScreenSize = state.ScreenSize,
            FontAtlasSize = state.Font.AtlasSize,
            Quads = state.Heap.GetGpuSpan<UiQuad>(quadsOffset, count),
            GlyphCells = state.Heap.GetGpuSpan<Vector4>(GlyphCellsOffset, UiFont.MaximumCellCount),
            Font = state.Font.Texture.GpuId,
            Icons = state.Icons.Texture.GpuId,
            Sampler = state.Sampler.GpuId,
            ConvertsToLinear = state.ConvertsToLinear ? 1 : 0,
            FontDistanceRange = state.Font.DistanceRange,
            IconCellSize = state.Icons.CellSize,
            IconColumnCount = (uint)state.Icons.ColumnCount,
            IconRowCount = (uint)state.Icons.RowCount,
            IconDistanceRange = state.Icons.DistanceRange,
            ShadowDeviation = UiShadow.Deviation * state.Scale
        };
        commands.BindPipeline(state.Pipeline);
        commands.Draw(state.Heap.GpuAddressAt(argumentsOffset), count * VerticesPerQuad);
    }

    public static void AddShadow(in UiRectangle caster)
    {
        ref var state = ref State;
        var topLeft = (caster.Position + new Vector2(0, UiShadow.OffsetY)) * state.Scale;
        var bottomRight = topLeft + (caster.Size * state.Scale);
        var reach = new Vector2(UiShadow.Reach * state.Scale);
        ref var quad = ref AddQuad(
            ref state,
            topLeft - reach,
            bottomRight + reach,
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        quad.ShapeTopLeft = topLeft;
        quad.ShapeBottomRight = bottomRight;
        quad.Color = UiShadow.Color;
        quad.Kind = UiQuadKind.Shadow;
    }

    private static void AddGradient(
        in UiRectangle rectangle,
        UiQuadKind kind,
        float hue,
        float inset)
    {
        ref var state = ref State;
        var topLeft = rectangle.Position * state.Scale;
        ref var quad = ref AddQuad(
            ref state,
            topLeft,
            topLeft + (rectangle.Size * state.Scale),
            out var isAdded);
        if (!isAdded)
        {
            return;
        }

        quad.CornerRadii = new Vector4(state.FrameSettings.RadiusSmall * state.Scale);
        quad.Color = new Vector4(0, 0, 0, hue);
        quad.BorderWidth = inset * state.Scale;
        quad.Kind = kind;
    }

    private static ref UiQuad AddQuad(
        ref UiState state,
        Vector2 shapeTopLeft,
        Vector2 shapeBottomRight,
        out bool isAdded)
    {
        var topLeft = shapeTopLeft;
        var bottomRight = shapeBottomRight;
        isAdded = false;
        if (!state.Clips.IsEmpty)
        {
            ref readonly var clip = ref state.Clips[^1];
            var clipTopLeft = clip.Position * state.Scale;
            var clipBottomRight = clipTopLeft + (clip.Size * state.Scale);
            topLeft = Vector2.Max(topLeft, clipTopLeft);
            bottomRight = Vector2.Min(bottomRight, clipBottomRight);
        }

        if (topLeft.X >= bottomRight.X || topLeft.Y >= bottomRight.Y)
        {
            return ref Unsafe.NullRef<UiQuad>();
        }

        if (state.Quads.Count >= state.Quads.Capacity)
        {
            if (!state.IsFullLogged)
            {
                state.IsFullLogged = true;
                Log.Warning("The Ui has {0} shapes in a frame, as many as it was initialized for, so it leaves out the rest: give Ui.Initialize a larger count."u8, state.Quads.Capacity);
            }

            return ref Unsafe.NullRef<UiQuad>();
        }

        _ = state.Quads.Add(default);
        ref var quad = ref state.Quads[state.Quads.Count - 1];
        quad.TopLeft = topLeft;
        quad.BottomRight = bottomRight;
        quad.ShapeTopLeft = shapeTopLeft;
        quad.ShapeBottomRight = shapeBottomRight;
        isAdded = true;
        return ref quad;
    }

    public static void AddClip(in UiRectangle clip)
    {
        if (!State.Clips.Add(clip))
        {
            Checks.Fail("Ui.PushClip was called {0} times without Ui.PopClip, more than it can hold."u8, MaximumClipDepth);
        }
    }

    internal static void StartQuadRun(int layerIndex)
    {
        ref var state = ref State;
        var run = new UiQuadRun
        {
            LayerIndex = layerIndex,
            QuadStart = state.Quads.Count
        };
        if (!state.QuadRuns.Add(run))
        {
            Checks.Fail("The Ui began and ended layers {0} times in a frame, more than it can hold."u8, MaximumQuadRunCount);
        }
    }

    private static int CopyQuadRuns(
        Span<UiQuad> destination,
        int count,
        int layerIndex)
    {
        ref var state = ref State;
        var quads = state.Quads.AsSpan();
        var runs = state.QuadRuns.AsSpan();
        for (var i = 0; i < runs.Length; i++)
        {
            if (runs[i].LayerIndex != layerIndex)
            {
                continue;
            }

            var end = i + 1 < runs.Length ? runs[i + 1].QuadStart : quads.Length;
            var run = quads[runs[i].QuadStart..end];
            run.CopyTo(destination[count..]);
            count += run.Length;
        }

        return count;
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
