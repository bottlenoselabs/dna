// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class SpriteAnimationTests : IDisposable
{
    private const int FrameCount = 4;
    private const float FramesPerSecond = 30;
    private const float StepSeconds = 1f / 60;
    private const int StepsPerFrame = 2;
    private const float Tolerance = 0.0001f;

    private readonly World _world;
    private readonly AnimationClips _clips;

    public SpriteAnimationTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Sprite animation"u8);
        _clips = AnimationClips.Create(4);
        Animation.AddSystems(
            _world,
            _clips,
            StepSeconds);
    }

    public void Dispose()
    {
        _world.Destroy();
        _clips.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void WhenAnAnimationPlays_ThenEachFrameIsShownForItsWholeTime()
    {
        var entity = CreateAnimated(isLooping: false);

        for (var step = 0; step < FrameCount * StepsPerFrame; step++)
        {
            Assert.False(entity.Get<SpriteAnimation>().HasEnded);
            _world.Progress();
            AssertShowsFrame(step / StepsPerFrame, entity);
        }

        Assert.True(entity.Get<SpriteAnimation>().HasEnded);
    }

    [Fact]
    public void WhenAnAnimationPlaysPastItsEnd_ThenItStaysAtItsLastFrame()
    {
        var entity = CreateAnimated(isLooping: false);

        Progress(FrameCount * StepsPerFrame * 3);

        AssertShowsFrame(FrameCount - 1, entity);
        Assert.True(entity.Get<SpriteAnimation>().HasEnded);
    }

    [Fact]
    public void GivenAnAnimationThatEnded_WhenItsSecondsAreSetToZero_ThenItPlaysAgain()
    {
        var entity = CreateAnimated(isLooping: false);
        Progress(FrameCount * StepsPerFrame);

        entity.Get<SpriteAnimation>().Seconds = 0;
        _world.Progress();

        AssertShowsFrame(0, entity);
        Assert.False(entity.Get<SpriteAnimation>().HasEnded);
    }

    [Fact]
    public void GivenALoopingAnimation_WhenItPlaysManyLoops_ThenItKeepsItsTime()
    {
        var entity = CreateAnimated(isLooping: true);

        for (var step = 0; step < 10_000; step++)
        {
            _world.Progress();
            AssertShowsFrame(step / StepsPerFrame % FrameCount, entity);
        }

        Assert.False(entity.Get<SpriteAnimation>().HasEnded);
    }

    [Fact]
    public void GivenALoopingAnimationManyLoopsAhead_WhenItPlays_ThenItStaysInTheLoop()
    {
        var entity = CreateAnimated(isLooping: true);
        entity.Get<SpriteAnimation>().Seconds = ((FrameCount * 5) + 2) / FramesPerSecond;

        Progress(2);

        AssertShowsFrame(2, entity);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAnAnimationAtItsSecondFrame_WhenItsFramesPerSecondAreSetToZero_ThenItStaysAtThatFrame(bool isLooping)
    {
        var entity = CreateAnimated(isLooping);
        Progress(StepsPerFrame + 1);

        entity.Get<SpriteAnimation>().FramesPerSecond = 0;
        Progress(FrameCount * StepsPerFrame);

        AssertShowsFrame(1, entity);
        Assert.False(entity.Get<SpriteAnimation>().HasEnded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAnAnimationThatWasPausedAtItsSecondFrame_WhenItsFramesPerSecondAreSetAgain_ThenItGoesOnFromThere(bool isLooping)
    {
        var entity = CreateAnimated(isLooping);
        Progress(StepsPerFrame + 1);
        entity.Get<SpriteAnimation>().FramesPerSecond = 0;
        Progress(FrameCount * StepsPerFrame);

        entity.Get<SpriteAnimation>().FramesPerSecond = FramesPerSecond;

        _world.Progress();
        AssertShowsFrame(1, entity);
        _world.Progress();
        AssertShowsFrame(2, entity);
    }

    [Fact]
    public void GivenAnAnimationWithoutFrames_WhenItPlays_ThenItLeavesItsSprite()
    {
        var sprite = CreateFirstFrame();
        var entity = _world.CreateEntity().Set(sprite).Set(default(SpriteAnimation));

        _world.Progress();

        AssertShowsFrame(0, entity);
    }

    private static Sprite CreateFirstFrame()
    {
        return new Sprite
        {
            Size = Vector2.One,
            SourceMinimum = new Vector2(0.2f, 0.5f),
            SourceMaximum = new Vector2(0.4f, 1)
        };
    }

    private static void AssertShowsFrame(int frame, Entity entity)
    {
        ref readonly var sprite = ref entity.Get<Sprite>();
        Assert.Equal(0.2f + (frame * 0.2f), sprite.SourceMinimum.X, Tolerance);
        Assert.Equal(0.4f + (frame * 0.2f), sprite.SourceMaximum.X, Tolerance);
        Assert.Equal(0.5f, sprite.SourceMinimum.Y);
        Assert.Equal(1, sprite.SourceMaximum.Y);
    }

    private Entity CreateAnimated(bool isLooping)
    {
        var firstFrame = CreateFirstFrame();
        var animation = SpriteAnimation.Create(firstFrame, FrameCount, FramesPerSecond) with { IsLooping = isLooping };
        return _world.CreateEntity().Set(firstFrame).Set(animation);
    }

    private void Progress(int stepCount)
    {
        for (var step = 0; step < stepCount; step++)
        {
            _world.Progress();
        }
    }
}
