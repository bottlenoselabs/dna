// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class SharedShapeBatch : IDisposable
{
    private const float LargeBlurPixels = 40;

    private readonly Dictionary<ShapeBatchOptions, ShapeBatch> _batches = [];

    public static SharedShapeBatch Instance { get; } = new();

    public void Dispose()
    {
        Instance.Shutdown();
    }

    public static void InitializeOrSkip()
    {
        TestGpu.SkipUnlessItDraws();
        if (Gpu.IsInitialized)
        {
            return;
        }

        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
    }

    public static ShapeBatchOptions WithoutLimits(in ShapeBatchOptions options)
    {
        return options with
        {
            MaximumShapeCount = 0,
            MaximumPlaneCount = 0,
            MaximumClipCount = 0,
            MaximumGradientCount = 0,
            MaximumGradientStopCount = 0,
            MaximumLayerCount = 0
        };
    }

    public ShapeBatch GetEmpty(in ShapeBatchOptions options)
    {
        var shapes = GetWithPipelines(options);
        shapes.Clear();
        return shapes;
    }

    public ShapeBatch CreateWithSamePipelines(in ShapeBatchOptions options)
    {
        var created = GetWithPipelines(options).CreateWithSamePipelines(options);
        Assert.False(created.IsError, Utf8Strings.ToString(created.Error));
        return created.Value;
    }

    public void Shutdown()
    {
        foreach (var batch in _batches.Values)
        {
            batch.Destroy();
        }

        _batches.Clear();
        Gpu.Shutdown();
    }

    public static void MakeLayerTextures(ref ShapeBatch shapes)
    {
        var stack = MemoryStack.Create(Memory.Allocator);
        var commandPool = Gpu.CreateCommandPool().Value;
        var commands = commandPool.Begin();
        shapes.BeginLayer(0.5f);
        shapes.BeginLayer(0.5f);
        shapes.AddCircle(default, default, 1, default);
        shapes.EndLayer();
        shapes.EndLayer();
        shapes.BeginClip();
        shapes.AddCircle(default, default, 1, default);
        _ = shapes.EndClip();
        shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = 1 });
        shapes.BeginLayer(1, new ShapeLayerOptions { BlurPixels = LargeBlurPixels });
        shapes.AddRectangle(default, default, new Vector2(4), 0, default);
        shapes.EndLayer();
        shapes.EndLayer();
        _ = shapes.CreateFrameDrawer(
            Matrix4x4.Identity,
            new Vector2(ShapeBatchTests.Size),
            new MemoryAllocatorLinearCpu(stack),
            commands.MemoryGpu);
        commands.End();
        commandPool.Destroy();
        stack.Destroy();
    }

    public static ShapeBatch Create(in ShapeBatchOptions options)
    {
        var created = ShapeBatch.Create(options);
        Assert.False(created.IsError, Utf8Strings.ToString(created.Error));
        return created.Value;
    }

    private ShapeBatch GetWithPipelines(in ShapeBatchOptions options)
    {
        var pipelineOptions = WithoutLimits(options);
        if (!_batches.TryGetValue(pipelineOptions, out var batch))
        {
            batch = Create(pipelineOptions);
            if (pipelineOptions.DepthCompare == GpuCompare.None)
            {
                MakeLayerTextures(ref batch);
            }

            _batches.Add(pipelineOptions, batch);
        }

        return batch;
    }
}
