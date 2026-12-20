// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class CollisionOverlayTests : IDisposable
{
    private const int Size = 32;
    private const int BytesPerPixel = 4;
    private const float EighthTurn = MathF.PI / 4;
    private const uint Black = 0xFF000000;

    private static readonly Camera2D Camera = new()
    {
        Position = new Vector2(Size / 2),
        Size = new Vector2(Size)
    };

    private readonly World _world;
    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _target;
    private ulong _submitCount;

    public CollisionOverlayTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Overlay"u8);
        Transforms2D.AddSystems(_world);
        Collision2D.AddSystems(_world);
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
        Memory.Shutdown();
    }

    [Fact]
    public void NothingIsShownAtFirst()
    {
        InitializeOrSkip();
        SetLevel([Aabb2D.Create(new Vector2(16, 4), new Vector2(16, 4))], []);
        _ = CreateBox(Transform2D.Create(new Vector2(16, 16)));
        _world.Progress();

        Collision2D.AddOverlay(_world, Camera);

        Assert.False(_world.Get<CollisionOverlay>().IsShown);
        Assert.Equal(0, DebugDraw.TriangleCount);
        Assert.Equal(0, DebugDraw.LineCount);
    }

    [Fact]
    public void HidingTheGameAddsNothingToTheOverlay()
    {
        InitializeOrSkip();
        SetLevel([Aabb2D.Create(new Vector2(16, 4), new Vector2(16, 4))], []);
        _world.Get<CollisionOverlay>().IsGameHidden = true;

        Collision2D.AddOverlay(_world, Camera);

        Assert.False(_world.Get<CollisionOverlay>().IsShown);
        Assert.Equal(0, DebugDraw.TriangleCount);
        Assert.Equal(0, DebugDraw.LineCount);
    }

    [Fact]
    public void TheLevelsBoxesAndSlopesAreFilledAndOutlined()
    {
        InitializeOrSkip();
        var slopeBox = new Aabb2D
        {
            Minimum = new Vector2(20, 0),
            Maximum = new Vector2(30, 10)
        };
        var slope = new Slope2D
        {
            Box = slopeBox,
            IsRisingRight = true
        };
        SetLevel([Aabb2D.Create(new Vector2(8, 4), new Vector2(8, 4))], [slope]);
        _world.Get<CollisionOverlay>().IsLevelShown = true;

        Collision2D.AddOverlay(_world, Camera);

        Assert.Equal(3, DebugDraw.TriangleCount);
        Assert.Equal(7, DebugDraw.LineCount);
    }

    [Fact]
    public void ASlopeIsShownAsItsTriangle()
    {
        InitializeOrSkip();
        var slopeBox = new Aabb2D
        {
            Minimum = new Vector2(4, 4),
            Maximum = new Vector2(28, 28)
        };
        var slope = new Slope2D
        {
            Box = slopeBox,
            IsRisingRight = true
        };
        SetLevel([], [slope]);
        _world.Get<CollisionOverlay>().IsLevelShown = true;

        var pixels = DrawOverlay();

        Assert.NotEqual(Black, GetPixel(pixels, new Vector2(24, 8)));
        Assert.Equal(Black, GetPixel(pixels, new Vector2(8, 24)));
    }

    [Fact]
    public void AnEntitysBoxIsShownTurnedWithIt()
    {
        InitializeOrSkip();
        _ = CreateBox(Transform2D.Create(new Vector2(16, 16), EighthTurn, 1));
        _world.Get<CollisionOverlay>().AreBoxesShown = true;
        _world.Progress();

        var pixels = DrawOverlay();

        Assert.NotEqual(Black, GetPixel(pixels, new Vector2(16, 16)));
        Assert.NotEqual(Black, GetPixel(pixels, new Vector2(21, 16)));
        Assert.Equal(Black, GetPixel(pixels, new Vector2(23, 23)));
    }

    [Fact]
    public void EachPointsPathIsALine()
    {
        InitializeOrSkip();
        var point = _world.CreateEntity().Set(Transform2D.Create(new Vector2(2, 16))).Set(default(CollisionPoint2D));
        _world.Get<CollisionOverlay>().ArePathsShown = true;
        _world.Progress();
        point.Get<Transform2D>().Matrix.Translation = new Vector2(30, 16);
        _world.Progress();

        var pixels = DrawOverlay();

        Assert.NotEqual(Black, GetPixel(pixels, new Vector2(16, 16)));
        Assert.Equal(Black, GetPixel(pixels, new Vector2(16, 20)));
    }

    [Fact]
    public void EachHitIsABoxAndALineAlongItsNormal()
    {
        InitializeOrSkip();
        SetLevel([Aabb2D.Create(new Vector2(16, 4), new Vector2(16, 4))], []);
        var point = _world.CreateEntity().Set(Transform2D.Create(new Vector2(16, 20))).Set(default(CollisionPoint2D));
        _world.Get<CollisionOverlay>().AreHitsShown = true;
        _world.Progress();
        point.Get<Transform2D>().Matrix.Translation = new Vector2(16, 0);
        _world.Progress();

        Collision2D.AddOverlay(_world, Camera);

        Assert.Equal(1, _world.Get<CollisionHits>().Count);
        Assert.Equal(2, DebugDraw.TriangleCount);
        Assert.Equal(5, DebugDraw.LineCount);
    }

    private void InitializeOrSkip()
    {
        Assert.SkipUnless(GpuDevice.Api != GpuApi.None, "Built without a GPU, so nothing is drawn.");
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _target = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(DebugDraw.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }

    private void SetLevel(Aabb2D[] boxes, Slope2D[] slopes)
    {
        _world.Get<CollisionLevel>().Destroy();
        _world.Get<CollisionLevel>() = CollisionLevel.Create(boxes, slopes, 8).Value;
    }

    private Entity CreateBox(in Transform2D transform)
    {
        var box = new CollisionBox2D { Box = Aabb2D.Create(Vector2.Zero, new Vector2(6)) };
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
        Collision2D.AddOverlay(_world, Camera);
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
