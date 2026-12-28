// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[NotState]
internal struct ReplacingSystem : ISystem
{
    private ArrayBounded<int> _items;

    public void Run(World world)
    {
        if (_items.IsAlive)
        {
            _items.Destroy();
        }

        _items = Memory.LocalStack.CreateArrayBounded<int>(1);
    }

    public readonly void Destroy()
    {
        _items.Destroy();
    }
}
