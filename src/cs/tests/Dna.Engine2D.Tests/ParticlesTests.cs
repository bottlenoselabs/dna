// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

[Collection(nameof(Memory))]
public sealed class ParticlesTests : IDisposable
{
    private const float StepSeconds = 0.25f;
    private const float Tolerance = 0.001f;

    private readonly World _world;
    private readonly AnimationClips _clips;

    public ParticlesTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _world = World.Create("Particles"u8);
        _clips = AnimationClips.Create(4);
        Particles.AddSystems(_world, StepSeconds);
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
    public void WhenABurstIsEmitted_ThenItsParticlesMoveFromItsPositionInItsDirection()
    {
        var burst = CreateBurst(3) with
        {
            Position = new Vector2(10, 20),
            Depth = 7
        };
        Particles.Emit(_world, burst);

        Assert.Equal(3, Count());
        _world.Progress();

        var movedCount = 0;
        foreach (var table in _world.Query<Particle, WorldTransform>())
        {
            foreach (ref readonly var worldTransform in table.GetSpan<WorldTransform>())
            {
                movedCount++;
                AssertNear(new Vector2(11, 20), worldTransform.Matrix.Translation);
                Assert.Equal(7, worldTransform.Depth);
            }
        }

        Assert.Equal(3, movedCount);
    }

    [Fact]
    public void GivenAParticleWithAnAcceleration_WhenItMoves_ThenItFallsFasterAndFaster()
    {
        var burst = CreateBurst(1) with { UnitsPerSecondSquared = new Vector2(0, -16) };
        Particles.Emit(_world, burst);

        _world.Progress();
        _world.Progress();

        AssertNear(new Vector2(2, -3), GetFirstTransform().Matrix.Translation);
    }

    [Fact]
    public void GivenABurst_WhenItsTimeIsUp_ThenItsParticlesEnd()
    {
        Particles.Emit(_world, CreateBurst(5));

        for (var step = 0; step < 4; step++)
        {
            _world.Progress();
            Assert.Equal(5, Count());
        }

        _world.Progress();

        Assert.Equal(0, Count());
    }

    [Fact]
    public void GivenABurstWithRanges_WhenItIsEmitted_ThenItSpreadsWithinItsAngleSpeedsAndTimes()
    {
        var burst = CreateBurst(200) with
        {
            SpreadRadians = MathF.PI / 2,
            SlowestUnitsPerSecond = 2,
            FastestUnitsPerSecond = 6,
            ShortestSeconds = 1,
            LongestSeconds = 3
        };
        Particles.Emit(_world, burst);

        var least = new Vector2(float.MaxValue);
        var most = new Vector2(float.MinValue);
        foreach (var table in _world.Query<Particle>())
        {
            foreach (ref readonly var particle in table.GetSpan<Particle>())
            {
                var speed = particle.UnitsPerSecond.Length();
                Assert.InRange(speed, 2 - Tolerance, 6 + Tolerance);
                Assert.True(particle.UnitsPerSecond.X >= MathF.Abs(particle.UnitsPerSecond.Y) - Tolerance);
                Assert.InRange(particle.SecondsLeft, 1, 3);
                least = Vector2.Min(least, new Vector2(speed, particle.SecondsLeft));
                most = Vector2.Max(most, new Vector2(speed, particle.SecondsLeft));
            }
        }

        Assert.True(least.X < 2.5f && most.X > 5.5f);
        Assert.True(least.Y < 1.2f && most.Y > 2.8f);
    }

    [Fact]
    public void WhenTheSameBurstIsEmittedTwice_ThenItsParticlesMoveInOtherDirections()
    {
        var burst = CreateBurst(1) with { SpreadRadians = MathF.PI / 2 };

        Particles.Emit(_world, burst);
        Particles.Emit(_world, burst);

        var seen = new HashSet<Vector2>();
        foreach (var table in _world.Query<Particle>())
        {
            foreach (ref readonly var particle in table.GetSpan<Particle>())
            {
                _ = seen.Add(particle.UnitsPerSecond);
            }
        }

        Assert.Equal(2, seen.Count);
    }

    [Fact]
    public void WhenAParticleTurns_ThenItKeepsItsPlaceAndSize()
    {
        var particle = new Particle
        {
            RadiansPerSecond = MathF.PI,
            SecondsLeft = 1
        };
        var entity = _world.CreateEntity().Set(Transform.Create(new Vector2(5, 6))).Set(particle);

        _world.Progress();
        _world.Progress();

        ref readonly var matrix = ref entity.Get<Transform>().Matrix;
        AssertNear(new Vector2(5, 6), matrix.Translation);
        AssertNear(new Vector2(0, 1), new Vector2(matrix.M11, matrix.M12));
    }

    [Fact]
    public void GivenAParticleWithFrames_WhenItsTimePasses_ThenTheyPlayOverItsWholeTime()
    {
        var burst = CreateBurst(1) with { FrameCount = 4 };
        burst.Sprite.SourceMaximum = new Vector2(0.25f, 1);
        Particles.Emit(_world, burst);

        for (var step = 0; step < 4; step++)
        {
            _world.Progress();
            Assert.Equal(step * 0.25f, GetFirst<Sprite>(_world).SourceMinimum.X, Tolerance);
        }

        _world.Progress();

        Assert.Equal(0, Count());
    }

    [Fact]
    public void WhenTheSameBurstIsEmittedInTwoWorlds_ThenItIsTheSameInBoth()
    {
        var burst = CreateBurst(1) with { FastestUnitsPerSecond = 100 };
        var other = World.Create("Other"u8);
        Particles.AddSystems(other, StepSeconds);

        Particles.Emit(_world, burst);
        Particles.Emit(other, burst);

        var velocity = GetFirst<Particle>(_world).UnitsPerSecond;
        Assert.Equal(velocity, GetFirst<Particle>(other).UnitsPerSecond);

        other.Destroy();
    }

    private static ParticleBurst CreateBurst(int count)
    {
        return new ParticleBurst
        {
            Count = count,
            Direction = Vector2.UnitX,
            SlowestUnitsPerSecond = 4,
            FastestUnitsPerSecond = 4,
            ShortestSeconds = 1,
            LongestSeconds = 1
        };
    }

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.Equal(expected.X, actual.X, Tolerance);
        Assert.Equal(expected.Y, actual.Y, Tolerance);
    }

    private int Count()
    {
        return _world.Query<Particle>().Count;
    }

    private Transform GetFirstTransform()
    {
        return GetFirst<Transform>(_world);
    }

    private static T GetFirst<T>(World world)
        where T : unmanaged
    {
        foreach (var table in world.Query<Particle, T>())
        {
            return table.GetSpan<T>()[0];
        }

        throw new InvalidOperationException();
    }
}
