// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class InstanceTests : IDisposable
{
    private const int Size = 8;
    private const int BytesPerPixel = 4;
    private const long HeapSize = 4096;
    private const long InstancesOffset = 256;
    private const long CornersOffset = 512;
    private const long IndicesOffset = 1024;
    private const uint Red = 0xFF0000FF;
    private const uint Green = 0xFF00FF00;
    private const uint Black = 0xFF000000;

    private GpuHeap _heap;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private GpuRenderPipeline _pipeline;

    public InstanceTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenInstancesAreDrawn_ThenEachReadsItsOwnData()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        WriteCorners();

        var commands = BeginDrawing();
        commands.Draw(_heap.GpuAddressAt(0), 6, instanceCount: 2);
        commands.EndRenderPass();

        AssertHalves(Finish(commands), Red, Green);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(GpuIndexFormat.UInt16)]
    [InlineData(GpuIndexFormat.UInt32)]
    public void WhenInstancesAreDrawnWithIndexes_ThenEachReadsItsOwnData(GpuIndexFormat format)
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        WriteIndexedCorners(format);

        var commands = BeginDrawing();
        commands.DrawIndexed(
            _heap.GpuAddressAt(0),
            _heap.GpuAddressAt(IndicesOffset),
            6,
            format,
            instanceCount: 2);
        commands.EndRenderPass();

        AssertHalves(Finish(commands), Red, Green);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenADrawDoesNotSayHowManyInstances_ThenItIsOne()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        WriteCorners();

        var commands = BeginDrawing();
        commands.Draw(_heap.GpuAddressAt(0), 6);
        commands.EndRenderPass();

        AssertHalves(Finish(commands), Red, Black);
    }

    [Fact]
    public void WhenNoInstancesAreDrawn_ThenNothingIsDrawn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        WriteCorners();

        var commands = BeginDrawing();
        commands.Draw(_heap.GpuAddressAt(0), 6, instanceCount: 0);
        commands.DrawIndexed(
            _heap.GpuAddressAt(0),
            _heap.GpuAddressAt(IndicesOffset),
            6,
            GpuIndexFormat.UInt16,
            instanceCount: 0);
        commands.EndRenderPass();

        AssertHalves(Finish(commands), Black, Black);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenANegativeInstanceCountIsDrawn_ThenItIsAProblemAndNothingIsDrawn()
    {
        InitializeOrSkip();
        WriteCorners();

        var commands = BeginDrawing();
        commands.Draw(_heap.GpuAddressAt(0), 6, instanceCount: -1);
        commands.DrawIndexed(
            _heap.GpuAddressAt(0),
            _heap.GpuAddressAt(IndicesOffset),
            6,
            GpuIndexFormat.UInt16,
            instanceCount: -1);
        commands.EndRenderPass();

        var pixels = Finish(commands);
        if (TestGpu.Draws)
        {
            AssertHalves(pixels, Black, Black);
        }

        Assert.Equal(2, LogMessages.Messages.Count);
    }

    private static void AssertHalves(
        uint[] pixels,
        uint left,
        uint right)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                Assert.Equal(x < Size / 2 ? left : right, pixels[(y * Size) + x]);
            }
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
        var shader = Shaders.Instances;
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Rgba8Unorm
        };
        _pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();

        var instances = _heap.GetSpan<Instance>(InstancesOffset, 2);
        instances[0] = new Instance
        {
            Offset = Vector4.Zero,
            Color = new Vector4(1, 0, 0, 1)
        };
        instances[1] = new Instance
        {
            Offset = new Vector4(1, 0, 0, 0),
            Color = new Vector4(0, 1, 0, 1)
        };
        _heap.Get<Instances>(0) = new Instances
        {
            Corners = _heap.GetGpuSpan<Vector4>(CornersOffset, 6),
            Items = _heap.GetGpuSpan<Instance>(InstancesOffset, 2)
        };
    }

    private void WriteCorners()
    {
        Vector4[] corners =
        [
            new(-1, -1, 0, 1),
            new(0, -1, 0, 1),
            new(-1, 1, 0, 1),
            new(-1, 1, 0, 1),
            new(0, -1, 0, 1),
            new(0, 1, 0, 1)
        ];
        corners.CopyTo(_heap.GetSpan<Vector4>(CornersOffset, corners.Length));
    }

    private void WriteIndexedCorners(GpuIndexFormat format)
    {
        Vector4[] corners = [new(-1, -1, 0, 1), new(0, -1, 0, 1), new(-1, 1, 0, 1), new(0, 1, 0, 1)];
        corners.CopyTo(_heap.GetSpan<Vector4>(CornersOffset, corners.Length));
        if (format == GpuIndexFormat.UInt16)
        {
            ushort[] indices = [0, 1, 2, 2, 1, 3];
            indices.CopyTo(_heap.GetSpan<ushort>(IndicesOffset, indices.Length));
        }
        else
        {
            uint[] indices = [0, 1, 2, 2, 1, 3];
            indices.CopyTo(_heap.GetSpan<uint>(IndicesOffset, indices.Length));
        }
    }

    private GpuCommands BeginDrawing()
    {
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Vector4(0, 0, 0, 1)
        };
        commands.BeginRenderPass(renderPass);
        commands.BindPipeline(_pipeline);
        return commands;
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
