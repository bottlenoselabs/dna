// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly ref struct ShapePathPoints
{
    private readonly ReadOnlySpan<ShapePathPoint> _points;
    private readonly ReadOnlySpan<Vector2> _positions;
    private readonly float _width;

    public ShapePathPoints(ReadOnlySpan<ShapePathPoint> points)
    {
        _points = points;
    }

    public ShapePathPoints(ReadOnlySpan<Vector2> positions, float width)
    {
        _positions = positions;
        _width = width;
    }

    public int Count => _points.Length + _positions.Length;

    public ShapePathPoint this[int index]
    {
        get
        {
            if (_positions.IsEmpty)
            {
                return _points[index];
            }

            return new ShapePathPoint
            {
                Position = _positions[index],
                Width = _width
            };
        }
    }
}
