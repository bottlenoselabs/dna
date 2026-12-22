// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct SpriteAnimation
{
    private const float SmallestShareOfAFrame = 0.001f;

    public int FrameCount;
    public float FramesPerSecond;
    public float Seconds;
    public bool IsLooping;
    internal Vector2 FirstFrameMinimum;
    internal Vector2 FirstFrameMaximum;

    public readonly bool HasEnded => !IsLooping && ShownFrameCount >= FrameCount;

    internal readonly int ShownFrameCount => (int)((Seconds * FramesPerSecond) + SmallestShareOfAFrame);

    public static SpriteAnimation Create(
        in Sprite firstFrame,
        int frameCount,
        float framesPerSecond)
    {
        var frameWidth = firstFrame.SourceMaximum.X - firstFrame.SourceMinimum.X;
        var right = firstFrame.SourceMinimum.X + (frameWidth * frameCount);
        if (frameCount <= 0 || framesPerSecond <= 0 || right > 1 + (frameWidth * SmallestShareOfAFrame))
        {
            Checks.Fail("A SpriteAnimation needs a frame or more, all of them in its picture, and more than zero of them a second."u8);
            return default;
        }

        return new SpriteAnimation
        {
            FrameCount = frameCount,
            FramesPerSecond = framesPerSecond,
            FirstFrameMinimum = firstFrame.SourceMinimum,
            FirstFrameMaximum = firstFrame.SourceMaximum
        };
    }
}
