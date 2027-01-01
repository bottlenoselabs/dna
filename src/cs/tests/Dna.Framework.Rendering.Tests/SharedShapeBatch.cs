// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class SharedShapeBatch : IDisposable
{
    private ShapeBatch _shapes;
    private ShapeBatch _srgbShapes;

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

        if (!shared.IsAlive)
        {
            shared = Create(options);
        }

        var shapes = shared;
        shapes.Clear();
        return shapes;
    }

    public void Shutdown()
    {
        _shapes.Destroy();
        _srgbShapes.Destroy();
        Gpu.Shutdown();
    }

    public static ShapeBatch Create(in ShapeBatchOptions options)
    {
        var created = ShapeBatch.Create(options);
        Assert.False(created.IsError, Utf8Strings.ToString(created.Error));
        return created.Value;
    }
}
