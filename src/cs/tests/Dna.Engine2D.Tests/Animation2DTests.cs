// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class Animation2DTests : IDisposable
{
    private const float StepSeconds = 0.25f;
    private const float QuarterTurn = MathF.PI / 2;
    private const float Tolerance = 0.0001f;

    private readonly World _world;
    private AnimationClips2D _clips;

    public Animation2DTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Animation"u8);
        _clips = AnimationClips2D.Create();
        Animation2D.AddSystems(
            _world,
            _clips,
            StepSeconds);
        Transforms2D.AddSystems(_world);
    }

    public void Dispose()
    {
        _world.Destroy();
        _clips.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void APartMovesBetweenKeys()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[2];
        keys[0] = AnimationKey2D.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey2D.Create(0, 1, 0, new Vector2(8, 4));
        var clip = AddClip(1, isLooping: false, keys);
        var part = CreatePart(CreateCharacter(clip), default(AnimationPart2D));

        _world.Progress();

        AssertNear(new Vector2(2, 1), part.Get<Transform2D>().Matrix.Translation);
    }

    [Fact]
    public void APartTurnsBetweenKeys()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[2];
        keys[0] = AnimationKey2D.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey2D.Create(0, 0.5f, 2 * QuarterTurn, Vector2.Zero);
        var clip = AddClip(1, isLooping: false, keys);
        var part = CreatePart(CreateCharacter(clip), default(AnimationPart2D));

        _world.Progress();

        AssertTurnedBy(QuarterTurn, part.Get<Transform2D>().Matrix);
    }

    [Fact]
    public void AClipThatDoesntLoopStopsAtItsEnd()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[2];
        keys[0] = AnimationKey2D.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey2D.Create(0, 0.5f, 0, new Vector2(4, 0));
        var clip = AddClip(0.5f, isLooping: false, keys);
        var character = CreateCharacter(clip);
        var part = CreatePart(character, default(AnimationPart2D));

        for (var i = 0; i < 5; i++)
        {
            _world.Progress();
        }

        Assert.Equal(0.5f, character.Get<AnimationPlaying2D>().Seconds);
        AssertNear(new Vector2(4, 0), part.Get<Transform2D>().Matrix.Translation);
    }

    [Fact]
    public void ALoopingClipStartsAgainAfterItsEnd()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[1];
        keys[0] = AnimationKey2D.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(1, isLooping: true, keys);
        var character = CreateCharacter(clip);

        for (var i = 0; i < 5; i++)
        {
            _world.Progress();
        }

        Assert.Equal(0.25f, character.Get<AnimationPlaying2D>().Seconds);
    }

    [Fact]
    public void ALoopingClipMovesFromItsLastKeyBackToItsFirst()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[2];
        keys[0] = AnimationKey2D.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey2D.Create(0, 0.5f, 0, new Vector2(4, 0));
        var clip = AddClip(1, isLooping: true, keys);
        var playing = AnimationPlaying2D.Create(clip) with { Seconds = 0.5f };
        var character = _world.CreateEntity().Set(Transform2D.Identity).Set(playing);
        var part = CreatePart(character, default(AnimationPart2D));

        _world.Progress();

        AssertNear(new Vector2(2, 0), part.Get<Transform2D>().Matrix.Translation);
    }

    [Fact]
    public void SpeedScalesHowFastAClipPlays()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[1];
        keys[0] = AnimationKey2D.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(4, isLooping: false, keys);
        var playing = AnimationPlaying2D.Create(clip) with { Speed = 2 };
        var character = _world.CreateEntity().Set(Transform2D.Identity).Set(playing);

        _world.Progress();

        Assert.Equal(0.5f, character.Get<AnimationPlaying2D>().Seconds);
    }

    [Fact]
    public void APlayedBackwardLoopingClipWrapsToItsEnd()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[1];
        keys[0] = AnimationKey2D.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(1, isLooping: true, keys);
        var playing = AnimationPlaying2D.Create(clip) with { Speed = -1 };
        var character = _world.CreateEntity().Set(Transform2D.Identity).Set(playing);

        _world.Progress();

        Assert.Equal(0.75f, character.Get<AnimationPlaying2D>().Seconds);
    }

    [Fact]
    public void APartTurnsAroundItsPivotAtItsJoint()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[1];
        keys[0] = AnimationKey2D.Create(0, 0, QuarterTurn, Vector2.Zero);
        var clip = AddClip(1, isLooping: false, keys);
        var arm = new AnimationPart2D
        {
            Joint = new Vector2(10, 20),
            Pivot = new Vector2(-3, 0)
        };
        var character = _world.CreateEntity().Set(Transform2D.Create(new Vector2(100, 0))).Set(AnimationPlaying2D.Create(clip));
        var part = CreatePart(character, arm);

        _world.Progress();

        ref readonly var matrix = ref part.Get<WorldTransform2D>().Matrix;
        AssertNear(new Vector2(110, 23), matrix.Translation);
        AssertTurnedBy(QuarterTurn, matrix);
    }

    [Fact]
    public void AnAddedAngleTurnsAPartOnTopOfItsClip()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[1];
        keys[0] = AnimationKey2D.Create(0, 0, QuarterTurn, Vector2.Zero);
        var clip = AddClip(1, isLooping: false, keys);
        var arm = new AnimationPart2D { AddedAngle = QuarterTurn };
        var part = CreatePart(CreateCharacter(clip), arm);

        _world.Progress();

        AssertTurnedBy(2 * QuarterTurn, part.Get<Transform2D>().Matrix);
    }

    [Fact]
    public void EachPartFollowsItsOwnTrack()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[2];
        keys[0] = AnimationKey2D.Create(0, 0, 0, new Vector2(1, 0));
        keys[1] = AnimationKey2D.Create(2, 0, 0, new Vector2(0, 1));
        var clip = AddClip(1, isLooping: false, keys);
        var character = CreateCharacter(clip);
        var first = CreatePart(character, new AnimationPart2D { Track = 0 });
        var keyless = CreatePart(character, new AnimationPart2D { Track = 1 });
        var third = CreatePart(character, new AnimationPart2D { Track = 2 });
        var partBeyondTheTracks = new AnimationPart2D
        {
            Track = 3,
            Joint = new Vector2(5, 5)
        };
        var beyond = CreatePart(character, partBeyondTheTracks);

        _world.Progress();

        AssertNear(new Vector2(1, 0), first.Get<Transform2D>().Matrix.Translation);
        AssertNear(Vector2.Zero, keyless.Get<Transform2D>().Matrix.Translation);
        AssertNear(new Vector2(0, 1), third.Get<Transform2D>().Matrix.Translation);
        AssertNear(new Vector2(5, 5), beyond.Get<Transform2D>().Matrix.Translation);
    }

    [Fact]
    public void APartKeepsItsDepth()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[1];
        keys[0] = AnimationKey2D.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(1, isLooping: false, keys);
        var part = _world.CreateEntity()
            .Set(Transform2D.Identity with { Depth = -3 })
            .Set(default(AnimationPart2D))
            .Add<ChildOf>(CreateCharacter(clip));

        _world.Progress();

        Assert.Equal(-3, part.Get<Transform2D>().Depth);
    }

    [Fact]
    public void ChangingTheClipPosesThePartsFromTheNewOne()
    {
        Span<AnimationKey2D> standing = stackalloc AnimationKey2D[1];
        standing[0] = AnimationKey2D.Create(0, 0, 0, new Vector2(0, 2));
        Span<AnimationKey2D> crouching = stackalloc AnimationKey2D[1];
        crouching[0] = AnimationKey2D.Create(0, 0, 0, new Vector2(0, -2));
        var standingClip = AddClip(1, isLooping: true, standing);
        var crouchingClip = AddClip(1, isLooping: true, crouching);
        var character = CreateCharacter(standingClip);
        var part = CreatePart(character, default(AnimationPart2D));
        _world.Progress();

        character.Get<AnimationPlaying2D>() = AnimationPlaying2D.Create(crouchingClip);
        _world.Progress();

        AssertNear(new Vector2(0, -2), part.Get<Transform2D>().Matrix.Translation);
    }

    [Fact]
    public void APartOfACharacterWithNoClipIsAtRest()
    {
        var character = _world.CreateEntity().Set(Transform2D.Identity).Set(default(AnimationPlaying2D));
        var part = CreatePart(character, new AnimationPart2D { Joint = new Vector2(3, 4) });

        _world.Progress();

        AssertNear(new Vector2(3, 4), part.Get<Transform2D>().Matrix.Translation);
    }

    [Fact]
    public void ClipsAreNumberedFromOne()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[1];
        keys[0] = AnimationKey2D.Create(0, 0, 0, Vector2.Zero);

        var first = AddClip(1, isLooping: false, keys);
        var second = AddClip(1, isLooping: false, keys);

        Assert.True(default(AnimationClip2D).IsNone);
        Assert.False(first.IsNone);
        Assert.NotEqual(first, second);
        Assert.Equal(2, _clips.Count);
    }

    [Fact]
    public void AClipNeedsADuration()
    {
        var options = new AnimationClipOptions2D { DurationSeconds = 0 };

        var result = _clips.Add(options, default);

        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void AKeyOutsideItsClipIsAnError()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[1];
        keys[0] = AnimationKey2D.Create(0, 2, 0, Vector2.Zero);
        var options = new AnimationClipOptions2D { DurationSeconds = 1 };

        var result = _clips.Add(options, keys);

        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void AKeyOnATrackOutOfRangeIsAnError()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[1];
        keys[0] = AnimationKey2D.Create(AnimationClips2D.LargestTrackCount, 0, 0, Vector2.Zero);
        var options = new AnimationClipOptions2D { DurationSeconds = 1 };

        var result = _clips.Add(options, keys);

        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void KeysOutOfOrderAreAnError()
    {
        Span<AnimationKey2D> keys = stackalloc AnimationKey2D[2];
        keys[0] = AnimationKey2D.Create(1, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey2D.Create(0, 0.5f, 0, Vector2.Zero);
        var options = new AnimationClipOptions2D { DurationSeconds = 1 };

        var result = _clips.Add(options, keys);

        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
        Assert.Equal(0, _clips.Count);
    }

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.True(Vector2.Distance(expected, actual) < Tolerance, $"Expected {expected}, but it was {actual}.");
    }

    private static void AssertTurnedBy(float angle, in Matrix3x2 matrix)
    {
        var (sin, cos) = Maths.SinCos(angle);
        AssertNear(new Vector2(cos, sin), new Vector2(matrix.M11, matrix.M12));
    }

    private AnimationClip2D AddClip(
        float durationSeconds,
        bool isLooping,
        ReadOnlySpan<AnimationKey2D> keys)
    {
        var options = new AnimationClipOptions2D
        {
            DurationSeconds = durationSeconds,
            IsLooping = isLooping
        };
        return _clips.Add(options, keys).Value;
    }

    private Entity CreateCharacter(AnimationClip2D clip)
    {
        return _world.CreateEntity().Set(Transform2D.Identity).Set(AnimationPlaying2D.Create(clip));
    }

    private Entity CreatePart(Entity character, in AnimationPart2D part)
    {
        return _world.CreateEntity().Set(Transform2D.Identity).Set(part).Add<ChildOf>(character);
    }
}
