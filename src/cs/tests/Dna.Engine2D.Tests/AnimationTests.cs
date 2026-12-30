// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
[CollectionDefinition(nameof(Memory), DisableParallelization = true)]
public sealed class AnimationTests : IDisposable
{
    private const int MaximumClipCount = 4;
    private const float StepSeconds = 0.25f;
    private const float QuarterTurn = MathF.PI / 2;
    private const float Tolerance = 0.0001f;

    private readonly World _world;
    private AnimationClips _clips;

    public AnimationTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Animation"u8);
        _clips = AnimationClips.Create(MaximumClipCount);
        Animation.AddSystems(
            _world,
            _clips,
            StepSeconds);
        Transforms.AddSystems(_world);
    }

    public void Dispose()
    {
        _world.Destroy();
        _clips.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void GivenKeysWithTwoOffsets_WhenAClipPlays_ThenItsPartMovesBetweenThem()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[2];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey.Create(0, 1, 0, new Vector2(8, 4));
        var clip = AddClip(1, isLooping: false, keys);
        var part = CreatePart(CreateCharacter(clip), default(AnimationPart));

        _world.Progress();

        AssertNear(new Vector2(2, 1), part.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void GivenKeysWithTwoAngles_WhenAClipPlays_ThenItsPartTurnsBetweenThem()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[2];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey.Create(0, 0.5f, 2 * QuarterTurn, Vector2.Zero);
        var clip = AddClip(1, isLooping: false, keys);
        var part = CreatePart(CreateCharacter(clip), default(AnimationPart));

        _world.Progress();

        AssertTurnedBy(QuarterTurn, part.Get<Transform>().Matrix);
    }

    [Fact]
    public void GivenAClipThatDoesNotLoop_WhenItPlaysPastItsEnd_ThenItStopsThere()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[2];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey.Create(0, 0.5f, 0, new Vector2(4, 0));
        var clip = AddClip(0.5f, isLooping: false, keys);
        var character = CreateCharacter(clip);
        var part = CreatePart(character, default(AnimationPart));

        for (var i = 0; i < 5; i++)
        {
            _world.Progress();
        }

        Assert.Equal(0.5f, character.Get<AnimationPlaying>().Seconds);
        AssertNear(new Vector2(4, 0), part.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void GivenALoopingClip_WhenItPlaysPastItsEnd_ThenItStartsAgain()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(1, isLooping: true, keys);
        var character = CreateCharacter(clip);

        for (var i = 0; i < 5; i++)
        {
            _world.Progress();
        }

        Assert.Equal(0.25f, character.Get<AnimationPlaying>().Seconds);
    }

    [Fact]
    public void GivenALoopingClip_WhenItPlaysPastItsLastKey_ThenItsPartMovesBackToTheFirst()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[2];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey.Create(0, 0.5f, 0, new Vector2(4, 0));
        var clip = AddClip(1, isLooping: true, keys);
        var playing = AnimationPlaying.Create(clip) with { Seconds = 0.5f };
        var character = _world.CreateEntity().Set(Transform.Identity).Set(playing);
        var part = CreatePart(character, default(AnimationPart));

        _world.Progress();

        AssertNear(new Vector2(2, 0), part.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void GivenASpeed_WhenAClipPlays_ThenItsTimeIsScaledByIt()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(4, isLooping: false, keys);
        var playing = AnimationPlaying.Create(clip) with { Speed = 2 };
        var character = _world.CreateEntity().Set(Transform.Identity).Set(playing);

        _world.Progress();

        Assert.Equal(0.5f, character.Get<AnimationPlaying>().Seconds);
    }

    [Fact]
    public void GivenALoopingClipAtItsStart_WhenItPlaysBackward_ThenItWrapsToItsEnd()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(1, isLooping: true, keys);
        var playing = AnimationPlaying.Create(clip) with { Speed = -1 };
        var character = _world.CreateEntity().Set(Transform.Identity).Set(playing);

        _world.Progress();

        Assert.Equal(0.75f, character.Get<AnimationPlaying>().Seconds);
    }

    [Fact]
    public void GivenAPartWithAJointAndAPivot_WhenItsClipTurnsIt_ThenItTurnsAroundItsPivotAtItsJoint()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, QuarterTurn, Vector2.Zero);
        var clip = AddClip(1, isLooping: false, keys);
        var arm = new AnimationPart
        {
            Joint = new Vector2(10, 20),
            Pivot = new Vector2(-3, 0)
        };
        var character = _world.CreateEntity().Set(Transform.Create(new Vector2(100, 0))).Set(AnimationPlaying.Create(clip));
        var part = CreatePart(character, arm);

        _world.Progress();

        ref readonly var matrix = ref part.Get<WorldTransform>().Matrix;
        AssertNear(new Vector2(110, 23), matrix.Translation);
        AssertTurnedBy(QuarterTurn, matrix);
    }

    [Fact]
    public void GivenAPartWithAnAddedAngle_WhenItsClipTurnsIt_ThenItTurnsByBoth()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, QuarterTurn, Vector2.Zero);
        var clip = AddClip(1, isLooping: false, keys);
        var arm = new AnimationPart { AddedAngle = QuarterTurn };
        var part = CreatePart(CreateCharacter(clip), arm);

        _world.Progress();

        AssertTurnedBy(2 * QuarterTurn, part.Get<Transform>().Matrix);
    }

    [Fact]
    public void GivenPartsOnDifferentTracks_WhenAClipPlays_ThenEachFollowsItsOwn()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[2];
        keys[0] = AnimationKey.Create(0, 0, 0, new Vector2(1, 0));
        keys[1] = AnimationKey.Create(2, 0, 0, new Vector2(0, 1));
        var clip = AddClip(1, isLooping: false, keys);
        var character = CreateCharacter(clip);
        var first = CreatePart(character, new AnimationPart { Track = 0 });
        var keyless = CreatePart(character, new AnimationPart { Track = 1 });
        var third = CreatePart(character, new AnimationPart { Track = 2 });
        var partBeyondTheTracks = new AnimationPart
        {
            Track = 3,
            Joint = new Vector2(5, 5)
        };
        var beyond = CreatePart(character, partBeyondTheTracks);

        _world.Progress();

        AssertNear(new Vector2(1, 0), first.Get<Transform>().Matrix.Translation);
        AssertNear(Vector2.Zero, keyless.Get<Transform>().Matrix.Translation);
        AssertNear(new Vector2(0, 1), third.Get<Transform>().Matrix.Translation);
        AssertNear(new Vector2(5, 5), beyond.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void GivenAPartOfAPart_WhenTheCharactersClipPlays_ThenItFollowsTheClip()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[2];
        keys[0] = AnimationKey.Create(0, 0, QuarterTurn, new Vector2(1, 0));
        keys[1] = AnimationKey.Create(1, 0, QuarterTurn, new Vector2(0, 2));
        var character = CreateCharacter(AddClip(1, isLooping: false, keys));
        var arm = CreatePart(character, default(AnimationPart));
        var forearm = CreatePart(arm, new AnimationPart { Track = 1 });

        _world.Progress();

        AssertNear(new Vector2(0, 2), forearm.Get<Transform>().Matrix.Translation);
        AssertNear(new Vector2(-1, 0), forearm.Get<WorldTransform>().Matrix.Translation);
        AssertTurnedBy(2 * QuarterTurn, forearm.Get<WorldTransform>().Matrix);
    }

    [Fact]
    public void GivenAPartOfAPartWithItsOwnClip_WhenTheClipsPlay_ThenItFollowsTheNearestOne()
    {
        var character = CreateCharacter(AddStillClip(0, new Vector2(1, 0)));
        var arm = CreatePart(character, default(AnimationPart)).Set(AnimationPlaying.Create(AddStillClip(0, new Vector2(0, 3))));
        var forearm = CreatePart(arm, default(AnimationPart));

        _world.Progress();

        AssertNear(new Vector2(1, 0), arm.Get<Transform>().Matrix.Translation);
        AssertNear(new Vector2(0, 3), forearm.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void GivenACharacterWithNoClip_WhenItsParentsClipPlays_ThenItsPartsDoNotFollowIt()
    {
        var mount = CreateCharacter(AddStillClip(0, new Vector2(4, 0)));
        var rider = _world.CreateEntity().Set(Transform.Identity).Add<ChildOf>(mount);
        var part = CreatePart(rider, default(AnimationPart));

        _world.Progress();

        AssertNear(Vector2.Zero, part.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void GivenAPartWithADepth_WhenItsClipPlays_ThenItKeepsIt()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(1, isLooping: false, keys);
        var part = _world.CreateEntity()
            .Set(Transform.Identity with { Depth = -3 })
            .Set(default(AnimationPart))
            .Add<ChildOf>(CreateCharacter(clip));

        _world.Progress();

        Assert.Equal(-3, part.Get<Transform>().Depth);
    }

    [Fact]
    public void GivenACharacterPlayingAClip_WhenItsClipIsChanged_ThenItsPartIsPosedFromTheNewOne()
    {
        Span<AnimationKey> standing = stackalloc AnimationKey[1];
        standing[0] = AnimationKey.Create(0, 0, 0, new Vector2(0, 2));
        Span<AnimationKey> crouching = stackalloc AnimationKey[1];
        crouching[0] = AnimationKey.Create(0, 0, 0, new Vector2(0, -2));
        var standingClip = AddClip(1, isLooping: true, standing);
        var crouchingClip = AddClip(1, isLooping: true, crouching);
        var character = CreateCharacter(standingClip);
        var part = CreatePart(character, default(AnimationPart));
        _world.Progress();

        character.Get<AnimationPlaying>() = AnimationPlaying.Create(crouchingClip);
        _world.Progress();

        AssertNear(new Vector2(0, -2), part.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void GivenABlendTime_WhenACharactersClipIsChanged_ThenItsPartBlendsFromItsPoseToTheNewOne()
    {
        var part = CreatePart(CreateCharacter(AddStillClip(0, new Vector2(4, 0))), default(AnimationPart));
        _world.Progress();
        var character = part.GetTarget<ChildOf>();

        character.Get<AnimationPlaying>() = AnimationPlaying.Create(AddStillClip(QuarterTurn, new Vector2(0, 8)), 4 * StepSeconds);

        for (var step = 1; step <= 5; step++)
        {
            _world.Progress();
            var share = Math.Min(step / 4f, 1);
            AssertNear(Vector2.Lerp(new Vector2(4, 0), new Vector2(0, 8), share), part.Get<Transform>().Matrix.Translation);
            AssertTurnedBy(QuarterTurn * share, part.Get<Transform>().Matrix);
        }

        Assert.Equal(0, character.Get<AnimationPlaying>().BlendSeconds);
    }

    [Fact]
    public void GivenABlend_WhenAnotherInterruptsIt_ThenThePartGoesOnFromWhereItWas()
    {
        var character = CreateCharacter(AddStillClip(0, Vector2.Zero));
        var part = CreatePart(character, default(AnimationPart));
        _world.Progress();
        character.Get<AnimationPlaying>() = AnimationPlaying.Create(AddStillClip(0, new Vector2(8, 0)), 4 * StepSeconds);
        _world.Progress();
        _world.Progress();
        AssertNear(new Vector2(4, 0), part.Get<Transform>().Matrix.Translation);

        character.Get<AnimationPlaying>() = AnimationPlaying.Create(AddStillClip(0, new Vector2(4, 8)), 2 * StepSeconds);

        _world.Progress();
        AssertNear(new Vector2(4, 4), part.Get<Transform>().Matrix.Translation);
        _world.Progress();
        AssertNear(new Vector2(4, 8), part.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void GivenABlend_WhenAnAngleIsAddedToAPart_ThenTheAngleIsNotBlended()
    {
        var character = CreateCharacter(AddStillClip(0, Vector2.Zero));
        var part = CreatePart(character, default(AnimationPart));
        _world.Progress();
        character.Get<AnimationPlaying>() = AnimationPlaying.Create(AddStillClip(0, Vector2.Zero), 4 * StepSeconds);
        part.Get<AnimationPart>().AddedAngle = QuarterTurn;

        _world.Progress();

        AssertTurnedBy(QuarterTurn, part.Get<Transform>().Matrix);
    }

    [Fact]
    public void GivenACharacterThatNoStepHasSeen_WhenTheWorldIsPosed_ThenItsPartIsWhereItsClipPutsIt()
    {
        Transforms.AddSystems(_world);
        var character = CreateCharacter(AddStillClip(0, new Vector2(8, 4)));
        character.Get<Transform>() = Transform.Create(new Vector2(100, 50));
        var part = CreatePart(character, default(AnimationPart));

        Animation.Pose(_world);

        AssertNear(new Vector2(108, 54), part.Get<WorldTransform>().Matrix.Translation);
    }

    [Fact]
    public void GivenManyPartsThatNoStepHasSeen_WhenTheWorldIsPosed_ThenEachIsWhereItsClipPutsIt()
    {
        const int partCount = 40;
        var character = CreateCharacter(AddStillClip(0, new Vector2(8, 4)));
        var parts = Enumerable.Range(0, partCount).Select(_ => CreatePart(character, default)).ToArray();

        Animation.Pose(_world);

        Assert.All(parts, static part => AssertNear(new Vector2(8, 4), part.Get<WorldTransform>().Matrix.Translation));
    }

    [Fact]
    public void GivenABlend_WhenItsClipIsPosedAtATime_ThenTheBlendEnds()
    {
        var character = CreateCharacter(AddStillClip(0, Vector2.Zero));
        var part = CreatePart(character, default(AnimationPart));
        _world.Progress();
        var clip = AddStillClip(0, new Vector2(8, 0));
        character.Get<AnimationPlaying>() = AnimationPlaying.Create(clip, 4 * StepSeconds);
        _world.Progress();

        Animation.PoseAt(
            _world,
            clip,
            0);

        AssertNear(new Vector2(8, 0), part.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void GivenACharacterWithNoClip_WhenTheWorldProgresses_ThenItsPartIsAtRest()
    {
        var character = _world.CreateEntity().Set(Transform.Identity).Set(default(AnimationPlaying));
        var part = CreatePart(character, new AnimationPart { Joint = new Vector2(3, 4) });

        _world.Progress();

        AssertNear(new Vector2(3, 4), part.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void WhenClipsAreAdded_ThenEachHasItsOwnNumberAndNoneIsZero()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);

        var first = AddClip(1, isLooping: false, keys);
        var second = AddClip(1, isLooping: false, keys);

        Assert.True(default(AnimationClip).IsNone);
        Assert.False(first.IsNone);
        Assert.NotEqual(first, second);
        Assert.Equal(2, _clips.Count);
    }

    [Fact]
    public void GivenAsManyClipsAsThereCanBe_WhenAnotherIsAdded_ThenItIsAnErrorAndTheOthersStay()
    {
        var clip = AddClipOfTwoTracks();
        FillClips();
        var options = new AnimationClipOptions { DurationSeconds = 1 };

        var added = _clips.Add(options, default);

        Assert.Equal(ErrorCode.OutOfRange, added.Error.Code);
        Assert.Equal(MaximumClipCount, _clips.Count);
        AssertKeySeconds(clip, 0, [0, 1]);
    }

    [Fact]
    public void GivenAsManyClipsAsThereCanBe_WhenAnotherIsAddedFromItsFile_ThenItIsAnError()
    {
        FillClips();

        var added = _clips.AddFromFile("animation/wave.clip2d"u8);

        Assert.Equal(ErrorCode.OutOfRange, added.Error.Code);
        Assert.Equal(MaximumClipCount, _clips.Count);
    }

    [Fact]
    public void GivenClipsWithEdits_WhenTheyAreDestroyed_ThenTheirMemoryIsFreed()
    {
        var liveCount = Memory.Allocator.LiveCount;
        var clips = AnimationClips.Create(2);
        var clip = clips.AddFromFile("animation/wave.clip2d"u8).Value;
        Assert.False(clips.AddFromFile("animation/wave.clip2d"u8).IsError);
        Assert.False(clips.AddKey(clip, AnimationKey.Create(0, 0.5f, 0, Vector2.Zero)).IsError);
        Assert.False(clips.RemoveKey(clip, 1, 0).IsError);

        clips.Destroy();

        Assert.False(clips.IsAlive);
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void WhenAClipWithoutADurationIsAdded_ThenItIsAnError()
    {
        var options = new AnimationClipOptions { DurationSeconds = 0 };

        var result = _clips.Add(options, default);

        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenAClipWithAKeyAfterItsEndIsAdded_ThenItIsAnError()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 2, 0, Vector2.Zero);
        var options = new AnimationClipOptions { DurationSeconds = 1 };

        var result = _clips.Add(options, keys);

        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenAClipWithAKeyOnATrackOutOfRangeIsAdded_ThenItIsAnError()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(AnimationClips.LargestTrackCount, 0, 0, Vector2.Zero);
        var options = new AnimationClipOptions { DurationSeconds = 1 };

        var result = _clips.Add(options, keys);

        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    [Fact]
    public void WhenAClipWithKeysOutOfOrderIsAdded_ThenItIsAnError()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[2];
        keys[0] = AnimationKey.Create(1, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey.Create(0, 0.5f, 0, Vector2.Zero);
        var options = new AnimationClipOptions { DurationSeconds = 1 };

        var result = _clips.Add(options, keys);

        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
        Assert.Equal(0, _clips.Count);
    }

    [Fact]
    public void GivenAClipAddedFromItsCookedFile_WhenItPlays_ThenItsPartFollowsTheFilesKeys()
    {
        var clip = _clips.AddFromFile("animation/wave.clip2d"u8);
        Assert.False(clip.IsError);
        var part = CreatePart(CreateCharacter(clip.Value), new AnimationPart { Track = 1 });

        _world.Progress();

        AssertTurnedBy(QuarterTurn / 4, part.Get<Transform>().Matrix);
        AssertNear(new Vector2(1, 0), part.Get<Transform>().Matrix.Translation);
    }

    [Fact]
    public void WhenAClipThatIsNotCookedIsAdded_ThenItIsAnError()
    {
        var result = _clips.AddFromFile("animation/missing.clip2d"u8);

        Assert.True(result.IsError);
        Assert.Equal(0, _clips.Count);
    }

    [Fact]
    public void WhenAClipThatAssetyardDidNotCookIsAdded_ThenItIsAnError()
    {
        var result = _clips.AddFromFile("animation/damaged.clip2d"u8);

        Assert.Equal(ErrorCode.FileDamaged, result.Error.Code);
        Assert.Equal(0, _clips.Count);
    }

    [Fact]
    public void GivenACookedClip_WhenATrackIsLookedForByItsPartsName_ThenItIsFound()
    {
        var clip = _clips.AddFromFile("animation/wave.clip2d"u8);
        Assert.False(clip.IsError);

        Assert.True(_clips.TryFindTrack(clip.Value, "Body"u8, out var body));
        Assert.True(_clips.TryFindTrack(clip.Value, "Arm"u8, out var arm));
        Assert.Equal(0, body);
        Assert.Equal(1, arm);
    }

    [Fact]
    public void GivenACookedClip_WhenATrackIsLookedForByAnotherName_ThenItIsNotFound()
    {
        var clip = _clips.AddFromFile("animation/wave.clip2d"u8);
        Assert.False(clip.IsError);

        Assert.False(_clips.TryFindTrack(clip.Value, "Leg"u8, out _));
    }

    [Fact]
    public void GivenAClipAddedInCode_WhenATrackIsLookedForByName_ThenItIsNotFound()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(1, isLooping: false, keys);

        Assert.False(_clips.TryFindTrack(clip, "Body"u8, out _));
        Assert.False(_clips.TryFindTrack(clip, default, out _));
    }

    [Fact]
    public void WhenACookedClipWhoseNamesAreCutShortIsAdded_ThenItIsAnError()
    {
        var result = _clips.AddFromFile("animation/cutshort.clip2d"u8);

        Assert.Equal(ErrorCode.FileDamaged, result.Error.Code);
        Assert.Equal(0, _clips.Count);
    }

    [Fact]
    public void WhenAClipIsPosedAtATime_ThenOnlyTheCharactersPlayingItArePosedWithoutAStep()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[2];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey.Create(0, 1, 0, new Vector2(8, 4));
        var posed = AddClip(1, isLooping: false, keys);
        var other = AddClip(1, isLooping: false, keys);
        var posedCharacter = CreateCharacter(posed);
        var otherCharacter = CreateCharacter(other);
        var posedPart = CreatePart(posedCharacter, default(AnimationPart));
        var otherPart = CreatePart(otherCharacter, default(AnimationPart));
        _world.Progress();

        Animation.PoseAt(
            _world,
            posed,
            0.5f);

        Assert.Equal(0.5f, posedCharacter.Get<AnimationPlaying>().Seconds);
        AssertNear(new Vector2(4, 2), posedPart.Get<Transform>().Matrix.Translation);
        AssertNear(new Vector2(4, 2), posedPart.Get<WorldTransform>().Matrix.Translation);
        Assert.Equal(StepSeconds, otherCharacter.Get<AnimationPlaying>().Seconds);
        AssertNear(new Vector2(2, 1), otherPart.Get<WorldTransform>().Matrix.Translation);
    }

    [Fact]
    public void GivenAPartThatMovedInAStep_WhenItsClipIsPosedAtATime_ThenItIsNotDrawnBetweenSteps()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[2];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey.Create(0, 1, 0, new Vector2(8, 4));
        var clip = AddClip(1, isLooping: false, keys);
        var part = CreatePart(CreateCharacter(clip), default(AnimationPart));
        _world.Progress();
        _world.Progress();

        Animation.PoseAt(
            _world,
            clip,
            0.5f);

        AssertNear(new Vector2(4, 2), part.Get<WorldTransform>().GetDrawnMatrix(0).Translation);
    }

    [Fact]
    public void WhenAClipIsPosedAfterItsEndAndBeforeItsStart_ThenItStopsAtEach()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        var clip = AddClip(1, isLooping: true, keys);
        var character = CreateCharacter(clip);

        Animation.PoseAt(
            _world,
            clip,
            5);
        Assert.Equal(1, character.Get<AnimationPlaying>().Seconds);

        Animation.PoseAt(
            _world,
            clip,
            -1);
        Assert.Equal(0, character.Get<AnimationPlaying>().Seconds);
    }

    [Fact]
    public void GivenAClip_WhenAKeyIsAdded_ThenItIsInOrderOfItsTime()
    {
        var clip = AddClipOfTwoTracks();
        var nextClip = AddClipOfTwoTracks();
        var key = AnimationKey.Create(0, 0.5f, 0, new Vector2(9, 9));

        var added = _clips.AddKey(clip, key);

        Assert.False(added.IsError);
        Assert.Equal(1, added.Value);
        AssertKeySeconds(clip, 0, [0, 0.5f, 1]);
        Assert.Equal(new Vector2(9, 9), _clips.GetKeys(clip, 0)[1].Offset);
        AssertKeySeconds(clip, 1, [0.25f, 0.75f]);
        AssertKeySeconds(nextClip, 0, [0, 1]);
        AssertKeySeconds(nextClip, 1, [0.25f, 0.75f]);
    }

    [Fact]
    public void GivenAClipOfTwoTracks_WhenAKeyIsAddedToTheSecond_ThenTheFirstKeepsItsKeys()
    {
        var clip = AddClipOfTwoTracks();
        var key = AnimationKey.Create(1, 0.5f, 0, Vector2.Zero);

        Assert.False(_clips.AddKey(clip, key).IsError);

        AssertKeySeconds(clip, 0, [0, 1]);
        AssertKeySeconds(clip, 1, [0.25f, 0.5f, 0.75f]);
    }

    [Fact]
    public void GivenATrackWithoutKeys_WhenAKeyIsAdded_ThenTheTrackHasIt()
    {
        var clip = AddClipOfTwoTracks();
        Assert.False(_clips.RemoveKey(clip, 0, 0).IsError);
        Assert.False(_clips.RemoveKey(clip, 0, 0).IsError);
        Assert.Equal(0, _clips.GetKeys(clip, 0).Length);
        var key = AnimationKey.Create(0, 0.5f, 0, Vector2.Zero);

        Assert.False(_clips.AddKey(clip, key).IsError);

        AssertKeySeconds(clip, 0, [0.5f]);
        AssertKeySeconds(clip, 1, [0.25f, 0.75f]);
    }

    [Fact]
    public void GivenACharacterThatPlaysAClip_WhenAKeyIsAddedToIt_ThenItsPartMovesThroughTheKey()
    {
        var clip = AddClipOfTwoTracks();
        var part = CreatePart(CreateCharacter(clip), default(AnimationPart));
        var key = AnimationKey.Create(0, 0.5f, 0, new Vector2(9, 9));

        Assert.False(_clips.AddKey(clip, key).IsError);
        Animation.PoseAt(
            _world,
            clip,
            0.5f);

        AssertNear(new Vector2(9, 9), part.Get<Transform>().Matrix.Translation);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(0, -0.5f)]
    [InlineData(0, 1.5f)]
    [InlineData(0, float.NaN)]
    [InlineData(2, 0.5f)]
    [InlineData(-1, 0.5f)]
    public void WhenAKeyThatDoesNotFitItsClipIsAdded_ThenItIsAnErrorAndTheKeysStay(int track, float seconds)
    {
        var clip = AddClipOfTwoTracks();
        var key = AnimationKey.Create(track, seconds, 0, Vector2.Zero);

        var added = _clips.AddKey(clip, key);

        Assert.True(added.IsError);
        Assert.Equal(ErrorCode.OutOfRange, added.Error.Code);
        AssertKeySeconds(clip, 0, [0, 1]);
        AssertKeySeconds(clip, 1, [0.25f, 0.75f]);
    }

    [Fact]
    public void WhenAKeyIsChanged_ThenThePoseChanges()
    {
        var clip = AddClipOfTwoTracks();
        var part = CreatePart(CreateCharacter(clip), default(AnimationPart));
        var key = AnimationKey.Create(0, 0.5f, QuarterTurn, new Vector2(3, 5));

        Assert.False(_clips.SetKey(clip, 0, key).IsError);
        Animation.PoseAt(
            _world,
            clip,
            0.5f);

        AssertKeySeconds(clip, 0, [0.5f, 1]);
        AssertNear(new Vector2(3, 5), part.Get<Transform>().Matrix.Translation);
        AssertTurnedBy(QuarterTurn, part.Get<Transform>().Matrix);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(1, 2)]
    [InlineData(2, 0.5f)]
    [InlineData(-1, 0.5f)]
    public void WhenAKeyIsMovedPastTheKeysAroundItOrOutOfItsClip_ThenItIsAnErrorAndTheKeysStay(int index, float seconds)
    {
        var clip = AddClipOfTwoTracks();
        var key = AnimationKey.Create(0, seconds, 0, Vector2.Zero);

        var result = _clips.SetKey(clip, index, key);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
        AssertKeySeconds(clip, 0, [0, 1]);
    }

    [Fact]
    public void WhenAKeyIsRemoved_ThenTheOtherTracksAndClipsKeepTheirs()
    {
        var clip = AddClipOfTwoTracks();
        var nextClip = AddClipOfTwoTracks();

        Assert.False(_clips.RemoveKey(clip, 0, 0).IsError);

        AssertKeySeconds(clip, 0, [1]);
        AssertKeySeconds(clip, 1, [0.25f, 0.75f]);
        AssertKeySeconds(nextClip, 0, [0, 1]);
        AssertKeySeconds(nextClip, 1, [0.25f, 0.75f]);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(0, -1)]
    [InlineData(2, 0)]
    public void WhenAKeyThatIsNotThereIsRemoved_ThenItIsAnErrorAndTheKeysStay(int track, int index)
    {
        var clip = AddClipOfTwoTracks();

        Assert.True(_clips.RemoveKey(clip, track, index).IsError);
        AssertKeySeconds(clip, 0, [0, 1]);
    }

    [Fact]
    public void WhenAKeyIsRemovedFromNoClip_ThenItIsAnErrorAndTheOtherClipsKeysStay()
    {
        var clip = AddClipOfTwoTracks();

        Assert.True(_clips.RemoveKey(default, 0, 0).IsError);
        AssertKeySeconds(clip, 0, [0, 1]);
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

    private void AssertKeySeconds(
        AnimationClip clip,
        int track,
        ReadOnlySpan<float> expected)
    {
        var keys = _clips.GetKeys(clip, track);
        Assert.Equal(expected.Length, keys.Length);
        for (var i = 0; i < keys.Length; i++)
        {
            Assert.Equal(track, keys[i].Track);
            Assert.Equal(expected[i], keys[i].Seconds);
        }
    }

    private AnimationClip AddStillClip(float angle, Vector2 offset)
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[1];
        keys[0] = AnimationKey.Create(0, 0, angle, offset);
        return AddClip(1, isLooping: true, keys);
    }

    private void FillClips()
    {
        while (_clips.Count < MaximumClipCount)
        {
            _ = AddStillClip(0, Vector2.Zero);
        }
    }

    private AnimationClip AddClipOfTwoTracks()
    {
        Span<AnimationKey> keys = stackalloc AnimationKey[4];
        keys[0] = AnimationKey.Create(0, 0, 0, Vector2.Zero);
        keys[1] = AnimationKey.Create(0, 1, 0, new Vector2(8, 4));
        keys[2] = AnimationKey.Create(1, 0.25f, 0, Vector2.Zero);
        keys[3] = AnimationKey.Create(1, 0.75f, 0, Vector2.Zero);
        return AddClip(1, isLooping: false, keys);
    }

    private AnimationClip AddClip(
        float durationSeconds,
        bool isLooping,
        ReadOnlySpan<AnimationKey> keys)
    {
        var options = new AnimationClipOptions
        {
            DurationSeconds = durationSeconds,
            IsLooping = isLooping
        };
        return _clips.Add(options, keys).Value;
    }

    private Entity CreateCharacter(AnimationClip clip)
    {
        return _world.CreateEntity().Set(Transform.Identity).Set(AnimationPlaying.Create(clip));
    }

    private Entity CreatePart(Entity character, in AnimationPart part)
    {
        return _world.CreateEntity().Set(Transform.Identity).Set(part).Add<ChildOf>(character);
    }
}
