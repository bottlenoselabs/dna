// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor.Tests;

[Collection(nameof(Memory))]
public sealed class CollisionOverlayTests : IDisposable
{
    private const int Size = 32;
    private const int BytesPerPixel = 4;
    private const float EighthTurn = MathF.PI / 4;
    private const uint Black = 0xFF000000;

    private static readonly Camera Camera = new()
    {
        Position = new Vector2(Size / 2),
        Size = new Vector2(Size)
    };

    private readonly World _world;
    private CollisionOverlay _overlay;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _target;
    private ulong _submitCount;

    public CollisionOverlayTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize(new JobsOptions { WorkerCount = 3 }).IsError);
        _world = World.Create("Overlay"u8);
        Transforms.AddSystems(_world);
        Collision.AddSystems(_world);
    }

    public void Dispose()
    {
        if (GpuDevice.IsInitialized)
        {
            GpuDevice.WaitIdle();
        }

        _world.Get<CollisionLevel>().Destroy();
        _world.Destroy();
        DebugDraw.Shutdown();
        _target.Destroy();
        _commandPool.Destroy();
        _completion.Destroy();
        GpuDevice.Shutdown();
        Jobs.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void GivenANewWorld_WhenTheOverlayIsAdded_ThenNothingIsShown()
    {
        InitializeOrSkip();
        SetLevel([Aabb.Create(new Vector2(16, 4), new Vector2(16, 4))], []);
        _ = CreateBox(Transform.Create(new Vector2(16, 16)));
        _world.Progress();

        CollisionEditor.AddOverlay(_world, Camera, _overlay);

        Assert.False(_overlay.IsShown);
        Assert.Equal(0, DebugDraw.TriangleCount);
        Assert.Equal(0, DebugDraw.LineCount);
    }

    [Fact]
    public void GivenAHiddenGame_WhenTheOverlayIsAdded_ThenOnlyWhatHidesItIsAdded()
    {
        InitializeOrSkip();
        SetLevel([Aabb.Create(new Vector2(16, 4), new Vector2(16, 4))], []);
        _overlay.IsGameHidden = true;

        CollisionEditor.AddOverlay(_world, Camera, _overlay);

        Assert.False(_overlay.IsShown);
        Assert.Equal(2, DebugDraw.TriangleCount);
        Assert.Equal(0, DebugDraw.LineCount);
    }

    [Fact]
    public void GivenTheLevelIsShown_WhenTheOverlayIsAdded_ThenItsBoxesAndSlopesAreFilledAndOutlined()
    {
        InitializeOrSkip();
        var slopeBox = new Aabb
        {
            Minimum = new Vector2(20, 0),
            Maximum = new Vector2(30, 10)
        };
        var slope = new Slope
        {
            Box = slopeBox,
            IsRisingRight = true
        };
        SetLevel([Aabb.Create(new Vector2(8, 4), new Vector2(8, 4))], [slope]);
        _overlay.IsLevelShown = true;

        CollisionEditor.AddOverlay(_world, Camera, _overlay);

        Assert.Equal(3, DebugDraw.TriangleCount);
        Assert.Equal(7, DebugDraw.LineCount);
    }

    [Fact]
    public void GivenTheLevelIsShown_WhenTheOverlayIsDrawn_ThenASlopeIsItsTriangle()
    {
        InitializeOrSkip();
        var slopeBox = new Aabb
        {
            Minimum = new Vector2(4, 4),
            Maximum = new Vector2(28, 28)
        };
        var slope = new Slope
        {
            Box = slopeBox,
            IsRisingRight = true
        };
        SetLevel([], [slope]);
        _overlay.IsLevelShown = true;

        var pixels = DrawOverlay();

        Assert.NotEqual(Black, GetPixel(pixels, new Vector2(24, 8)));
        Assert.Equal(Black, GetPixel(pixels, new Vector2(8, 24)));
    }

    [Fact]
    public void GivenBoxesAreShown_WhenTheOverlayIsDrawn_ThenAnEntitysBoxIsTurnedWithIt()
    {
        InitializeOrSkip();
        _ = CreateBox(Transform.Create(new Vector2(16, 16), EighthTurn, 1));
        _overlay.AreBoxesShown = true;
        _world.Progress();

        var pixels = DrawOverlay();

        Assert.NotEqual(Black, GetPixel(pixels, new Vector2(16, 16)));
        Assert.NotEqual(Black, GetPixel(pixels, new Vector2(21, 16)));
        Assert.Equal(Black, GetPixel(pixels, new Vector2(23, 23)));
    }

    [Fact]
    public void GivenPathsAreShown_WhenTheOverlayIsDrawn_ThenAPointsPathIsALine()
    {
        InitializeOrSkip();
        var point = _world.CreateEntity().Set(Transform.Create(new Vector2(2, 16))).Set(default(CollisionPoint));
        _overlay.ArePathsShown = true;
        _world.Progress();
        point.Get<Transform>().Matrix.Translation = new Vector2(30, 16);
        _world.Progress();

        var pixels = DrawOverlay();

        Assert.NotEqual(Black, GetPixel(pixels, new Vector2(16, 16)));
        Assert.Equal(Black, GetPixel(pixels, new Vector2(16, 20)));
    }

    [Fact]
    public void GivenHitsAreShown_WhenTheOverlayIsAdded_ThenAHitIsABoxAndALine()
    {
        InitializeOrSkip();
        SetLevel([Aabb.Create(new Vector2(16, 4), new Vector2(16, 4))], []);
        var point = _world.CreateEntity().Set(Transform.Create(new Vector2(16, 20))).Set(default(CollisionPoint));
        _overlay.AreHitsShown = true;
        _world.Progress();
        point.Get<Transform>().Matrix.Translation = new Vector2(16, 0);
        _world.Progress();

        CollisionEditor.AddOverlay(_world, Camera, _overlay);

        Assert.Equal(1, _world.Get<CollisionHits>().Count);
        Assert.Equal(2, DebugDraw.TriangleCount);
        Assert.Equal(5, DebugDraw.LineCount);
    }

    private void InitializeOrSkip()
    {
        Assert.SkipUnless(GpuDevice.Api != GpuApi.None, "The tests run without a GPU, so nothing is drawn.");
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(DebugDraw.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }

    private void SetLevel(Aabb[] boxes, Slope[] slopes)
    {
        _world.Get<CollisionLevel>().Destroy();
        _world.Get<CollisionLevel>() = CollisionLevel.Create(boxes, slopes, 8).Value;
    }

    private Entity CreateBox(in Transform transform)
    {
        var box = new CollisionBox { Box = Aabb.Create(Vector2.Zero, new Vector2(6)) };
        return _world.CreateEntity().Set(transform).Set(box);
    }

    private static uint GetPixel(uint[] pixels, Vector2 position)
    {
        var x = (int)position.X;
        var y = Size - 1 - (int)position.Y;
        return pixels[(y * Size) + x];
    }

    private uint[] DrawOverlay()
    {
        CollisionEditor.AddOverlay(_world, Camera, _overlay);
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _target,
            ClearColor = new Vector4(0, 0, 0, 1)
        };
        commands.BeginRenderPass(renderPass);
        DebugDraw.Draw(
            commands,
            Camera.GetWorldToClip(),
            new Vector2(Size));
        commands.EndRenderPass();
        commands.End();
        _submitCount++;
        GpuDevice.Submit(commands, _completion, _submitCount);
        _completion.Wait(_submitCount);
        _commandPool.Reset();
        var bytes = new byte[Size * Size * BytesPerPixel];
        _target.ReadPixels(bytes);
        var pixels = new uint[Size * Size];
        Buffer.BlockCopy(bytes, 0, pixels, 0, bytes.Length);
        return pixels;
    }
}
