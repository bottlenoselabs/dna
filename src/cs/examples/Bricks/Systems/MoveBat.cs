// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal readonly struct MoveBat : ISystem
{
    private const float UnitsPerSecond = 260;

    private readonly Entity _bat;

    public MoveBat(Entity bat)
    {
        _bat = bat;
    }

    public void Run(World world)
    {
        ref readonly var controls = ref world.Get<Controls>();
        ref var matrix = ref _bat.Get<Transform>().Matrix;
        var position = matrix.Translation;
        var movement = controls.MoveDirection * UnitsPerSecond * world.Get<StepTime>().Seconds;
        var x = controls.IsFollowingMouse ? controls.MouseX : position.X + movement;
        const float halfWidth = BatFunctions.Width / 2f;
        var inside = Room.Inside;
        position.X = Math.Clamp(x, inside.Minimum.X + halfWidth, inside.Maximum.X - halfWidth);
        matrix.Translation = position;
    }

    public void Destroy()
    {
    }
}
