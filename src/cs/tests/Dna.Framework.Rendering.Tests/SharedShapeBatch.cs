// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class SharedShapeBatch : IDisposable
{
    private ShapeBatch _shapes;
    private ShapeBatch _srgbShapes;
    private ShapeBatch _multisampledShapes;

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

    public ShapeBatch GetEmpty(in ShapeBatchOptions options)
    {
        ref var shared = ref _shapes;
        if (options.ColorFormat == GpuPixelFormat.Rgba8Srgb)
        {
            shared = ref _srgbShapes;
        }
        else if (options.IsMultisampled)
        {
            shared = ref _multisampledShapes;
        }

        if (!shared.IsAlive)
        {
            shared = Create(options);
            MakeLayerTextures(ref shared);
        }

        var shapes = shared;
        shapes.Clear();
        return shapes;
    }

    public void Shutdown()
    {
        _shapes.Destroy();
        _srgbShapes.Destroy();
        _multisampledShapes.Destroy();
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
}
