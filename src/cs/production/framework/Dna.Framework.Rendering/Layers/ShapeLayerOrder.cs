// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ShapeLayerOrder : IComparable<ShapeLayerOrder>
{
    public int Index;
    public int Level;
    public float Height;

    public readonly int CompareTo(ShapeLayerOrder other)
    {
        if (Level != other.Level)
        {
            return Level > other.Level ? -1 : 1;
        }

        if (Height != other.Height)
        {
            return Height > other.Height ? -1 : 1;
        }

        return Index.CompareTo(other.Index);
    }
}
