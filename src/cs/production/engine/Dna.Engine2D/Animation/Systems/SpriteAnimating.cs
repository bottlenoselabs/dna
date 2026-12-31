// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct SpriteAnimating : ISystem
{
    public static float BudgetShare => 0.006f;

    private readonly EntityQuery _animated;
    private readonly float _stepSeconds;

    public SpriteAnimating(World world, float stepSeconds)
    {
        _animated = world.Query<SpriteAnimation, Sprite>();
        _stepSeconds = stepSeconds;
    }

    public void Run(World world)
    {
        foreach (var table in _animated)
        {
            var animations = table.GetSpan<SpriteAnimation>();
            var sprites = table.GetSpan<Sprite>();
            for (var row = 0; row < animations.Length; row++)
            {
                ref var animation = ref animations[row];
                if (animation.FrameCount > 0 && animation.FramesPerSecond > 0 && !animation.HasEnded)
                {
                    ShowFrame(animation, ref sprites[row]);
                    Advance(ref animation);
                }
            }
        }
    }

    public void Destroy()
    {
    }

    private static void ShowFrame(in SpriteAnimation animation, ref Sprite sprite)
    {
        var frame = Math.Clamp(animation.ShownFrameCount, 0, animation.FrameCount - 1);
        var frameWidth = animation.FirstFrameMaximum.X - animation.FirstFrameMinimum.X;
        var firstFrameToFrame = new Vector2(frame * frameWidth, 0);
        sprite.SourceMinimum = animation.FirstFrameMinimum + firstFrameToFrame;
        sprite.SourceMaximum = animation.FirstFrameMaximum + firstFrameToFrame;
    }

    private void Advance(ref SpriteAnimation animation)
    {
        animation.Seconds += _stepSeconds;
        if (animation.IsLooping)
        {
            var loopCount = animation.ShownFrameCount / animation.FrameCount;
            animation.Seconds -= loopCount * animation.FrameCount / animation.FramesPerSecond;
        }
    }
}
