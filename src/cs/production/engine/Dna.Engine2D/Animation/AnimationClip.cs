// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[UsesOnlyArguments]
public readonly struct AnimationClip : IEquatable<AnimationClip>
{
    public AnimationClip(int number)
    {
        Number = number;
    }

    public bool IsNone => Number == 0;

    public int Number { get; }

    public static bool operator ==(AnimationClip left, AnimationClip right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(AnimationClip left, AnimationClip right)
    {
        return !left.Equals(right);
    }

    public bool Equals(AnimationClip other)
    {
        return Number == other.Number;
    }

    public override bool Equals(object? obj)
    {
        return obj is AnimationClip other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Number;
    }
}
