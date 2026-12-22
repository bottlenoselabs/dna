// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal readonly struct MoveBall : ISystem
{
    private static readonly Vector2 HalfSize = new(BallFunctions.Size / 2f);
    private static readonly Vector2 BatHalfSize = new Vector2(BatFunctions.Width, BatFunctions.Height) / 2;
    private static readonly Vector2 BrickHalfSize = new Vector2(BrickFunctions.Width, BrickFunctions.Height) / 2;

    private readonly EntityQuery _bricks;
    private readonly Entity _bat;
    private readonly Entity _ball;
    private readonly GpuTexture _trailPicture;
    private readonly GpuTexture _flashPicture;

    public MoveBall(
        World world,
        Entity bat,
        Entity ball,
        in Pictures pictures)
    {
        _bricks = BrickFunctions.Query(world);
        _bat = bat;
        _ball = ball;
        _trailPicture = pictures.Get(Picture.Trail);
        _flashPicture = pictures.Get(Picture.Flash);
    }

    public void Run(World world)
    {
        ref var ball = ref _ball.Get<Ball>();
        ref var matrix = ref _ball.Get<Transform>().Matrix;
        var batPosition = _bat.Get<Transform>().Matrix.Translation;
        if (ball.IsOnBat)
        {
            matrix.Translation = batPosition + new Vector2(0, BatHalfSize.Y + HalfSize.Y);
            if (world.Get<Controls>().IsLaunching)
            {
                ball.IsOnBat = false;
                ball.UnitsPerSecond = BallFunctions.GetVelocityOffBat(BatHalfSize.X / 2);
            }

            return;
        }

        var position = matrix.Translation;
        EffectFunctions.CreateTrail(world, _trailPicture, position);
        var displacement = ball.UnitsPerSecond * world.Get<StepTime>().Seconds;
        var inside = Room.Inside;

        var across = position + new Vector2(displacement.X, 0);
        var isAtSide = across.X - HalfSize.X < inside.Minimum.X || across.X + HalfSize.X > inside.Maximum.X;
        if (isAtSide || TryBreakBrick(world, across))
        {
            ball.UnitsPerSecond.X = -ball.UnitsPerSecond.X;
            across = position;
        }

        var moved = across + new Vector2(0, displacement.Y);
        var isAtCeiling = moved.Y + HalfSize.Y > inside.Maximum.Y;
        if (isAtCeiling || TryBreakBrick(world, moved))
        {
            ball.UnitsPerSecond.Y = -ball.UnitsPerSecond.Y;
            moved = across;
        }

        var isFalling = ball.UnitsPerSecond.Y < 0;
        if (isFalling && Aabb.Create(moved, HalfSize).Overlaps(Aabb.Create(batPosition, BatHalfSize)))
        {
            ball.UnitsPerSecond = BallFunctions.GetVelocityOffBat(moved.X - batPosition.X);
        }

        ball.IsOnBat = moved.Y + HalfSize.Y < inside.Minimum.Y;
        matrix.Translation = moved;
    }

    public void Destroy()
    {
    }

    private bool TryBreakBrick(World world, Vector2 position)
    {
        var ballBox = Aabb.Create(position, HalfSize);
        foreach (var table in _bricks)
        {
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            for (var row = 0; row < transforms.Length; row++)
            {
                var brickPosition = transforms[row].Matrix.Translation;
                if (ballBox.Overlaps(Aabb.Create(brickPosition, BrickHalfSize)))
                {
                    EffectFunctions.CreateFlash(world, _flashPicture, brickPosition);
                    table.GetEntities()[row].Destroy();
                    return true;
                }
            }
        }

        return false;
    }
}
