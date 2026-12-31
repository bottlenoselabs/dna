// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class ViewportTests : IDisposable
{
    private const int Size = 64;
    private const long HeapSize = 4096;
    private const long VerticesOffset = 256;

    private static readonly Vector4 Red = new(1, 0, 0, 1);
    private static readonly ColorSrgb Blue = new(0, 0, 255);
    private static readonly GpuViewport Area = new()
    {
        Position = new Vector2(8, 20),
        Size = new Vector2(40, 32)
    };

    private readonly byte[] _pixels = new byte[Size * Size * GpuTexture.BytesPerPixel];

    public ViewportTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenAViewport_WhenATriangleIsDrawn_ThenItIsOnlyInTheViewportAndItsTopIsUp()
    {
        InitializeOrSkip();

        Draw((commands, arguments) =>
        {
            commands.SetViewport(Area);
            commands.Draw(arguments, 3);
        });

        Assert.True(IsRed(28, 50));
        Assert.True(IsRed(28, 26));
        Assert.True(IsRed(9, 51));
        Assert.True(IsRed(46, 51));
        Assert.False(IsRed(10, 22));
        Assert.False(IsRed(45, 22));
        Assert.Equal(0, CountRedOutsideArea());
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAViewport_WhenALargerTriangleIsDrawn_ThenItIsCutAtTheViewportsEdges()
    {
        InitializeOrSkip();

        Draw(
            (commands, arguments) =>
            {
                commands.SetViewport(Area);
                commands.Draw(arguments, 3);
            },
            8);

        Assert.True(IsRed(8, 20));
        Assert.True(IsRed(47, 20));
        Assert.True(IsRed(8, 51));
        Assert.True(IsRed(47, 51));
        Assert.Equal(0, CountRedOutsideArea());
    }

    [Fact]
    public void GivenAViewport_WhenTheWholeTargetsIsSet_ThenADrawIsOnAllOfItAgain()
    {
        InitializeOrSkip();

        Draw(
            (commands, arguments) =>
            {
                commands.SetViewport(Area);
                commands.SetViewport(new GpuViewport { Size = new Vector2(Size) });
                commands.Draw(arguments, 3);
            },
            8);

        Assert.True(IsRed(0, 0));
        Assert.True(IsRed(Size - 1, Size - 1));
    }

    [Fact]
    public void GivenARenderPassWithAViewport_WhenAnotherStarts_ThenItHasTheWholeTarget()
    {
        InitializeOrSkip();

        Draw((commands, _) => commands.SetViewport(Area), 8);

        Draw((commands, arguments) => commands.Draw(arguments, 3), 8);

        Assert.True(IsRed(0, 0));
        Assert.True(IsRed(Size - 1, Size - 1));
    }

    [Fact]
    public void WhenAViewportIsEmptyOrOutsideARenderPass_ThenItIsAProblem()
    {
        InitializeOrSkip();
        var commandPool = GpuDevice.CreateCommandPool().Value;
        var commands = commandPool.Begin();
        commands.SetViewport(Area);
        commands.End();
        commandPool.Destroy();
        Assert.Single(LogMessages.Messages);

        Draw(
            (commandsOfPass, arguments) =>
            {
                commandsOfPass.SetViewport(default);
                commandsOfPass.Draw(arguments, 3);
            },
            8);

        Assert.Equal(2, LogMessages.Messages.Count);
        Assert.True(IsRed(0, 0));
    }

    [Fact]
    public void GivenATexture_WhenAViewportIsCreatedFromIt_ThenItIsTheWholeTexture()
    {
        InitializeOrSkip();
        var texture = GpuDevice.CreateRenderTexture(Size, 32, GpuFormat.Rgba8Unorm).Value;

        var viewport = GpuViewport.Create(texture);
        texture.Destroy();

        Assert.Equal(Vector2.Zero, viewport.Position);
        Assert.Equal(new Vector2(Size, 32), viewport.Size);
    }

    private static void InitializeOrSkip()
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private void Draw(Action<GpuCommands, ulong> draw, float scale = 1)
    {
        var target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        var heap = GpuDevice.CreateHeap(HeapSize).Value;
        var shader = Shaders.Triangle;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        var completion = GpuDevice.CreateTimeline().Value;
        var commandPool = GpuDevice.CreateCommandPool().Value;
        var vertices = heap.GetSpan<TriangleVertex>(VerticesOffset, 3);
        vertices[0] = CreateVertex(-scale, -scale);
        vertices[1] = CreateVertex(scale, -scale);
        vertices[2] = CreateVertex(0, scale);
        heap.Get<Triangle>(0) = new Triangle { Vertices = heap.GetGpuSpan<TriangleVertex>(VerticesOffset, 3) };

        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = Blue
        };
        commands.BeginRenderPass(renderPass);
        commands.BindPipeline(pipeline);
        draw(commands, heap.GpuAddressAt(0));
        commands.EndRenderPass();
        commands.End();
        GpuDevice.Submit(commands, completion, 1);
        completion.Wait(1);
        target.ReadPixels(_pixels);
        commandPool.Destroy();
        completion.Destroy();
        pipeline.Destroy();
        heap.Destroy();
        target.Destroy();
    }

    private static TriangleVertex CreateVertex(float x, float y)
    {
        return new TriangleVertex
        {
            Position = new Vector4(x, y, 0, 1),
            Color = Red
        };
    }

    private int CountRedOutsideArea()
    {
        var count = 0;
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var isInside = x is >= 8 and < 48 && y is >= 20 and < 52;
                count += !isInside && IsRed(x, y) ? 1 : 0;
            }
        }

        return count;
    }

    private bool IsRed(int x, int y)
    {
        return _pixels[((y * Size) + x) * GpuTexture.BytesPerPixel] == 255;
    }
}
