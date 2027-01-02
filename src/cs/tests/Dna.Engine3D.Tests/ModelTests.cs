// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Engine3D.Tests;

[CollectionDefinition(nameof(Memory), DisableParallelization = true)]
[Collection(nameof(Memory))]
public sealed class ModelTests : IDisposable
{
    private const int Size = 8;
    private const int BytesPerPixel = 4;
    private const int VertexCount = 8;
    private const int IndexCount = 12;
    private const int VertexCountOffset = 4;
    private const int IndexCountOffset = 8;
    private const int HeaderBytes = 36;
    private const int VertexBytes = 36;
    private const uint Black = 0xFF000000;
    private const uint Red = 0xFF0000FF;
    private const uint Green = 0xFF00FF00;

    private readonly string _name = $"damaged-{Guid.NewGuid():N}.model3d";
    private readonly string _damagedPath;
    private readonly byte[] _flag;

    public ModelTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var cookedFolder = DotNetFile.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt")).Trim();
        _damagedPath = Path.Combine(cookedFolder, "models", _name);
        _flag = DotNetFile.ReadAllBytes(Path.Combine(cookedFolder, "models", "flag.model3d"));
    }

    public void Dispose()
    {
        DnaGpu.Shutdown();
        Memory.Shutdown();
        DotNetFile.Delete(_damagedPath);
    }

    [Fact]
    public void WhenACookedModelIsRead_ThenItHasItsVerticesAndItsIndexes()
    {
        InitializeOrSkip();

        var model = Model.ReadFromFile("models/flag.model3d"u8).Value;

        Assert.True(model.IsAlive);
        Assert.Equal(VertexCount, model.VertexCount);
        Assert.Equal(IndexCount, model.IndexCount);
        Assert.Equal(VertexCount, model.Vertices.Count);
        model.Destroy();
    }

    [Fact]
    public void GivenAModel_WhenItIsDestroyed_ThenItIsNotAliveAndItsMemoryIsFreed()
    {
        InitializeOrSkip();
        Model.ReadFromFile("models/flag.model3d"u8).Value.Destroy();
        var liveCount = Memory.Allocator.LiveCount;
        var model = Model.ReadFromFile("models/flag.model3d"u8).Value;

        model.Destroy();
        model.Destroy();

        Assert.False(model.IsAlive);
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void WhenAModelWasNeverRead_ThenItIsNotAlive()
    {
        var model = default(Model);

        model.Destroy();

        Assert.False(model.IsAlive);
    }

    [Fact]
    public void WhenAModelThatIsNotThereIsRead_ThenItIsAnError()
    {
        Assert.Equal(ErrorCode.FileMissing, Model.ReadFromFile("models/nothing.model3d"u8).Error.Code);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 2)]
    [InlineData(VertexCountOffset, 0)]
    [InlineData(VertexCountOffset, -1)]
    [InlineData(VertexCountOffset, VertexCount + 1)]
    [InlineData(VertexCountOffset, Model.LargestVertexCount + 1)]
    [InlineData(VertexCountOffset, int.MaxValue)]
    [InlineData(IndexCountOffset, 0)]
    [InlineData(IndexCountOffset, -3)]
    [InlineData(IndexCountOffset, IndexCount - 3)]
    [InlineData(IndexCountOffset, IndexCount + 3)]
    [InlineData(IndexCountOffset, int.MaxValue - 1)]
    public void GivenADamagedHeader_WhenAModelIsRead_ThenItIsAnError(int offset, int number)
    {
        var damaged = _flag[..];
        BinaryPrimitives.WriteInt32LittleEndian(damaged.AsSpan(offset), number);

        AssertDamaged(damaged);
    }

    [Theory]
    [InlineData(-2, 192)]
    [InlineData(VertexCount, 0)]
    [InlineData(Model.LargestVertexCount + 1, 3)]
    public void GivenCountsOutOfRangeThatFitTheLength_WhenAModelIsRead_ThenItIsAnError(int vertexCount, int indexCount)
    {
        var damaged = new byte[HeaderBytes + (vertexCount * VertexBytes) + (indexCount * sizeof(ushort))];
        _flag.AsSpan(0, HeaderBytes).CopyTo(damaged);
        BinaryPrimitives.WriteInt32LittleEndian(damaged.AsSpan(VertexCountOffset), vertexCount);
        BinaryPrimitives.WriteInt32LittleEndian(damaged.AsSpan(IndexCountOffset), indexCount);

        AssertDamaged(damaged);
    }

    [Fact]
    public void GivenATriangleThatIsNotWhole_WhenAModelIsRead_ThenItIsAnError()
    {
        var damaged = _flag[..^sizeof(ushort)];
        BinaryPrimitives.WriteInt32LittleEndian(damaged.AsSpan(IndexCountOffset), IndexCount - 1);

        AssertDamaged(damaged);
    }

    [Fact]
    public void GivenAnIndexWithoutAVertex_WhenAModelIsRead_ThenItIsAnError()
    {
        var damaged = _flag[..];
        BinaryPrimitives.WriteUInt16LittleEndian(damaged.AsSpan(damaged.Length - sizeof(ushort)), VertexCount);

        AssertDamaged(damaged);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(11)]
    [InlineData(35)]
    [InlineData(36)]
    [InlineData(300)]
    public void GivenAFileThatIsCutShort_WhenAModelIsRead_ThenItIsAnError(int length)
    {
        AssertDamaged(_flag[..length]);
    }

    [Fact]
    public void WhenTwoInstancesOfAModelAreDrawn_ThenEachHasItsTrianglesAndTheirColors()
    {
        Assert.SkipUnless(DnaGpu.Api != GpuApi.None, "The tests run without a GPU, so nothing is drawn.");
        InitializeOrSkip();
        var model = Model.ReadFromFile("models/flag.model3d"u8).Value;

        var pixels = Draw(model, 2);

        Assert.Equal([Green, Green, Red, Red], ReadQuarters(pixels));
        model.Destroy();
    }

    [Fact]
    public void WhenAModelIsDrawn_ThenItIsOneInstance()
    {
        Assert.SkipUnless(DnaGpu.Api != GpuApi.None, "The tests run without a GPU, so nothing is drawn.");
        InitializeOrSkip();
        var model = Model.ReadFromFile("models/flag.model3d"u8).Value;

        var pixels = Draw(model);

        Assert.Equal([Green, Black, Red, Black], ReadQuarters(pixels));
        model.Destroy();
    }

    private static void InitializeOrSkip()
    {
        var initialized = DnaGpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
    }

    private static byte[] Draw(Model model, int? instanceCount = null)
    {
        var shader = GpuShader.ReadFromFile("shaders/model.shader"u8);
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuPixelFormat.Rgba8Unorm
        };
        var pipeline = DnaGpu.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        var target = DnaGpu.CreateRenderTexture(Size, Size, GpuPixelFormat.Rgba8Unorm).Value;
        var completion = DnaGpu.CreateTimeline().Value;
        var commandPool = DnaGpu.CreateCommandPool().Value;
        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = target,
            ClearColor = new Color(0, 0, 0)
        };
        var arguments = commands.MemoryGpu.CreateArguments(new Scene { Vertices = model.Vertices });
        commands.BeginRenderPass(renderPass);
        commands.BindPipeline(pipeline);
        if (instanceCount.HasValue)
        {
            model.Draw(commands, arguments.GpuAddress, instanceCount.Value);
        }
        else
        {
            model.Draw(commands, arguments.GpuAddress);
        }

        commands.EndRenderPass();
        commands.End();
        DnaGpu.Submit(commands, completion, 1);
        completion.Wait(1);
        var pixels = new byte[Size * Size * BytesPerPixel];
        target.ReadPixels(pixels);
        return pixels;
    }

    private static uint[] ReadQuarters(byte[] pixels)
    {
        return [ReadPixel(pixels, 1, 1), ReadPixel(pixels, 6, 1), ReadPixel(pixels, 1, 6), ReadPixel(pixels, 6, 6)];
    }

    private static uint ReadPixel(
        byte[] pixels,
        int x,
        int y)
    {
        return BinaryPrimitives.ReadUInt32LittleEndian(pixels.AsSpan(((y * Size) + x) * BytesPerPixel));
    }

    private void AssertDamaged(byte[] bytes)
    {
        DotNetFile.WriteAllBytes(_damagedPath, bytes);
        var liveCount = Memory.Allocator.LiveCount;

        var result = Model.ReadFromFile(System.Text.Encoding.UTF8.GetBytes($"models/{_name}"));

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.FileDamaged, result.Error.Code);
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }
}
