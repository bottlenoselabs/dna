// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public readonly struct AnimationClip2D : IEquatable<AnimationClip2D>
{
    internal AnimationClip2D(int number)
    {
        Number = number;
    }

    public bool IsNone => Number == 0;

    internal int Number { get; }

    public static bool operator ==(AnimationClip2D left, AnimationClip2D right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(AnimationClip2D left, AnimationClip2D right)
    {
        return !left.Equals(right);
    }

    public bool Equals(AnimationClip2D other)
    {
        return Number == other.Number;
    }

    public override bool Equals(object? obj)
    {
        return obj is AnimationClip2D other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Number;
    }
}
