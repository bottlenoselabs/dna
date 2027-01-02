// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ShapeLayerShelves
{
    private Vector2 _next;
    private float _bottom;

    public bool TryPlace(
        Vector2 size,
        Vector2 textureSize,
        out Vector2 position)
    {
        if (_next.X + size.X > textureSize.X)
        {
            _next = new Vector2(0, _bottom);
        }

        position = _next;
        if (size.X > textureSize.X || position.Y + size.Y > textureSize.Y)
        {
            return false;
        }

        _next.X += size.X;
        _bottom = Math.Max(_bottom, position.Y + size.Y);
        return true;
    }
}
