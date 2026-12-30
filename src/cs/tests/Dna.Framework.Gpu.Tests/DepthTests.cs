// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.


namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class DepthTests : IDisposable
{
    private const int Size = 8;
    private const int BytesPerPixel = 4;
    private const int TriangleCount = 4;
    private const long HeapSize = 4096;
    private const long ArgumentsSize = 256;
    private const long VerticesOffset = 1024;
    private const long IndicesOffset = 2048;
    private const long ImageOffset = 3072;
    private const float Far = 0.25f;
    private const float Near = 0.75f;
    private const uint Red = 0xFF0000FF;
    private const uint Green = 0xFF00FF00;
    private const uint Black = 0xFF000000;

    private static readonly Vector4 RedColor = new(1, 0, 0, 1);
    private static readonly Vector4 GreenColor = new(0, 1, 0, 1);
    private static readonly Vector4 BlackColor = new(0, 0, 0, 1);

    private GpuHeap _heap;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private GpuTexture _depth;
    private int _triangleCount;

    public DepthTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(GpuCompare.Greater, 0f, Near, Far, Red)]
    [InlineData(GpuCompare.Greater, 0f, Far, Near, Green)]
    [InlineData(GpuCompare.Greater, 0f, Near, Near, Red)]
    [InlineData(GpuCompare.GreaterOrEqual, 0f, Near, Near, Green)]
    [InlineData(GpuCompare.Less, 1f, Near, Far, Green)]
    [InlineData(GpuCompare.Less, 1f, Far, Near, Red)]
    [InlineData(GpuCompare.Less, 1f, Near, Near, Red)]
    [InlineData(GpuCompare.LessOrEqual, 1f, Near, Near, Green)]
    [InlineData(GpuCompare.Equal, Near, Near, Far, Red)]
    [InlineData(GpuCompare.None, 0f, Near, Far, Green)]
    public void WhenTrianglesAreDrawnOverEachOther_ThenTheDepthDecidesWhatIsSeen(
        GpuCompare compare,
        float clearDepth,
        float redDepth,
        float greenDepth,
        uint expected)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pipeline = CreatePipeline(compare, isDepthWritten: true);

        var commands = _commandPool.Begin();
        BeginRenderPass(commands, _depth, clearDepth);
        commands.BindPipeline(pipeline);
        DrawTriangle(commands, RedColor, redDepth);
        DrawTriangle(commands, GreenColor, greenDepth);
        commands.EndRenderPass();

        Assert.All(Finish(commands), pixel => Assert.Equal(expected, pixel));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(GpuCompare.Less, 0f)]
    [InlineData(GpuCompare.LessOrEqual, 0f)]
    [InlineData(GpuCompare.Greater, 1f)]
    [InlineData(GpuCompare.GreaterOrEqual, 1f)]
    public void GivenAClearDepthThatHidesEverything_WhenATriangleIsDrawn_ThenItIsAProblemAndIsHidden(GpuCompare compare, float clearDepth)
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(compare, isDepthWritten: true);

        var commands = _commandPool.Begin();
        BeginRenderPass(commands, _depth, clearDepth);
        commands.BindPipeline(pipeline);
        DrawTriangle(commands, RedColor, Near);
        commands.EndRenderPass();

        AssertEveryPixel(commands, Black);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenADepthThatIsNotWritten_WhenAFartherTriangleIsDrawn_ThenItIsNotHidden()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pipeline = CreatePipeline(GpuCompare.Greater, isDepthWritten: false);

        var commands = _commandPool.Begin();
        BeginRenderPass(commands, _depth, 0);
        commands.BindPipeline(pipeline);
        DrawTriangle(commands, RedColor, Near);
        DrawTriangle(commands, GreenColor, Far);
        commands.EndRenderPass();

        Assert.All(Finish(commands), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void GivenAPipelineWithoutDepth_WhenItDrawsAFartherTriangle_ThenItIsDrawnOverEverything()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var withDepth = CreatePipeline(GpuCompare.Greater, isDepthWritten: true);
        var withoutDepth = CreatePipeline(GpuCompare.None, isDepthWritten: false);

        var commands = _commandPool.Begin();
        BeginRenderPass(commands, _depth, 0);
        commands.BindPipeline(withDepth);
        DrawTriangle(commands, RedColor, Near);
        commands.BindPipeline(withoutDepth);
        DrawTriangle(commands, GreenColor, Far);
        commands.EndRenderPass();

        Assert.All(Finish(commands), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void GivenARenderPassThatWroteTheDepth_WhenAnotherBegins_ThenItClearsTheDepth()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pipeline = CreatePipeline(GpuCompare.Greater, isDepthWritten: true);

        var commands = _commandPool.Begin();
        BeginRenderPass(commands, _depth, 0);
        commands.BindPipeline(pipeline);
        DrawTriangle(commands, RedColor, Near);
        commands.EndRenderPass();
        BeginRenderPass(commands, _depth, 0);
        commands.BindPipeline(pipeline);
        DrawTriangle(commands, GreenColor, Far);
        commands.EndRenderPass();

        Assert.All(Finish(commands), static pixel => Assert.Equal(Green, pixel));
    }

    [Fact]
    public void GivenARenderPassThatKeepsItsDepth_WhenALaterOneReadsIt_ThenItHasWhatWasWritten()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var trianglePipeline = CreatePipeline(GpuCompare.Greater, isDepthWritten: true);
        var imagePipeline = CreateDepthImagePipeline();
        _heap.Get<DepthImage>(ImageOffset) = new DepthImage { Depth = _depth.GpuId };

        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = BlackColor,
            DepthTarget = _depth,
            IsDepthKept = true
        };
        commands.BeginRenderPass(renderPass);
        commands.BindPipeline(trianglePipeline);
        DrawTriangle(commands, RedColor, Near);
        commands.EndRenderPass();
        BeginRenderPass(commands, default, 0);
        commands.BindPipeline(imagePipeline);
        commands.Draw(_heap.GpuAddressAt(ImageOffset), 3);
        commands.EndRenderPass();

        var expectedRed = (int)MathF.Round(Near * 255);
        Assert.All(Finish(commands), pixel =>
        {
            Assert.InRange((int)(pixel & 0xFF), expectedRed - 1, expectedRed + 1);
            Assert.Equal(Black, pixel & 0xFFFFFF00);
        });
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(GpuIndexFormat.UInt16)]
    [InlineData(GpuIndexFormat.UInt32)]
    public void WhenATriangleIsDrawnWithIndexes_ThenTheyChooseItsVertices(GpuIndexFormat format)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        var pipeline = CreatePipeline(GpuCompare.None, isDepthWritten: false);
        var vertices = _heap.GetSpan<TriangleVertex>(VerticesOffset, 6);
        WriteTriangle(vertices[..3], RedColor, 0);
        WriteTriangle(vertices[3..], GreenColor, 0);
        if (format == GpuIndexFormat.UInt16)
        {
            ushort[] indices = [5, 3, 4];
            indices.CopyTo(_heap.GetSpan<ushort>(IndicesOffset, indices.Length));
        }
        else
        {
            uint[] indices = [5, 3, 4];
            indices.CopyTo(_heap.GetSpan<uint>(IndicesOffset, indices.Length));
        }

        _heap.Get<Triangle>(0) = new Triangle { Vertices = _heap.GetGpuSpan<TriangleVertex>(VerticesOffset, 3) };

        var commands = _commandPool.Begin();
        BeginRenderPass(commands, default, 0);
        commands.BindPipeline(pipeline);
        commands.DrawIndexed(_heap.GpuAddressAt(0), _heap.GpuAddressAt(IndicesOffset), 3, format);
        commands.EndRenderPass();

        Assert.All(Finish(commands), static pixel => Assert.Equal(Green, pixel));
    }

    [Theory]
    [InlineData(1, GpuIndexFormat.UInt16)]
    [InlineData(2, GpuIndexFormat.UInt32)]
    public void GivenIndexesThatStartInTheMiddleOfOne_WhenTheyAreDrawn_ThenItIsAProblemAndNothingIsDrawn(long offset, GpuIndexFormat format)
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(GpuCompare.None, isDepthWritten: false);

        var commands = _commandPool.Begin();
        BeginRenderPass(commands, default, 0);
        commands.BindPipeline(pipeline);
        commands.DrawIndexed(_heap.GpuAddressAt(0), _heap.GpuAddressAt(IndicesOffset + offset), 3, format);
        commands.EndRenderPass();

        AssertEveryPixel(commands, Black);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoDepthTarget_WhenAPipelineWithDepthDraws_ThenItIsAProblemAndNothingIsHidden()
    {
        InitializeOrSkip();
        var pipeline = CreatePipeline(GpuCompare.Greater, isDepthWritten: true);

        var commands = _commandPool.Begin();
        BeginRenderPass(commands, default, 0);
        commands.BindPipeline(pipeline);
        DrawTriangle(commands, RedColor, Near);
        DrawTriangle(commands, GreenColor, Far);
        commands.EndRenderPass();

        AssertEveryPixel(commands, Green);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenADepthTargetOfAnotherSize_WhenARenderPassBegins_ThenItIsAProblem()
    {
        InitializeOrSkip();
        var larger = GpuDevice.CreateRenderTexture(Size * 2, Size, GpuFormat.Depth32Float).Value;

        var commands = _commandPool.Begin();
        BeginRenderPass(commands, larger, 0);
        commands.EndRenderPass();
        _ = Finish(commands);

        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenADepthTextureIsNotMadeWithCreateRenderTexture_ThenItIsAnError()
    {
        InitializeOrSkip();
        var textureOptions = new GpuTextureOptions
        {
            Width = Size,
            Height = Size,
            Format = GpuFormat.Depth32Float
        };

        var texture = GpuDevice.CreateTexture(textureOptions);

        Assert.Equal(GpuFormat.Depth32Float, _depth.Format);
        Assert.True(texture.IsError);
        Assert.Equal(ErrorCode.NotSupported, texture.Error.Code);
    }

    private static GpuRenderPipeline CreatePipeline(GpuCompare compare, bool isDepthWritten)
    {
        var shader = Shaders.Triangle;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm,
            DepthCompare = compare,
            IsDepthWritten = isDepthWritten
        };
        var created = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();
        return created.Value;
    }

    private static GpuRenderPipeline CreateDepthImagePipeline()
    {
        var shader = Shaders.DepthImage;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm
        };
        var created = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();
        return created.Value;
    }

    private static void WriteTriangle(
        Span<TriangleVertex> vertices,
        Vector4 color,
        float depth)
    {
        Vector2[] corners = [new(-1, -1), new(3, -1), new(-1, 3)];
        for (var i = 0; i < corners.Length; i++)
        {
            vertices[i] = new TriangleVertex
            {
                Position = new Vector4(corners[i], depth, 1),
                Color = color
            };
        }
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _heap = GpuDevice.CreateHeap(HeapSize).Value;
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        _depth = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Depth32Float).Value;
    }

    private void BeginRenderPass(
        GpuCommands commands,
        GpuTexture depthTarget,
        float clearDepth)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = BlackColor,
            DepthTarget = depthTarget,
            ClearDepth = clearDepth
        };
        commands.BeginRenderPass(renderPass);
    }

    private void DrawTriangle(
        GpuCommands commands,
        Vector4 color,
        float depth)
    {
        Assert.True(_triangleCount < TriangleCount);
        var verticesOffset = VerticesOffset + (_triangleCount * ArgumentsSize);
        var argumentsOffset = _triangleCount * ArgumentsSize;
        _triangleCount++;
        WriteTriangle(_heap.GetSpan<TriangleVertex>(verticesOffset, 3), color, depth);
        _heap.Get<Triangle>(argumentsOffset) = new Triangle { Vertices = _heap.GetGpuSpan<TriangleVertex>(verticesOffset, 3) };
        commands.Draw(_heap.GpuAddressAt(argumentsOffset), 3);
    }

    private void AssertEveryPixel(GpuCommands commands, uint expected)
    {
        var pixels = Finish(commands);
        if (TestGpu.Draws)
        {
            Assert.All(pixels, pixel => Assert.Equal(expected, pixel));
        }
    }

    private uint[] Finish(GpuCommands commands)
    {
        commands.End();
        GpuDevice.Submit(commands, _completion, 1);
        _completion.Wait(1);
        var pixels = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
