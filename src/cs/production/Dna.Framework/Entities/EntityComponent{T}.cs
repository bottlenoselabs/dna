// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct EntityComponent<T>
    where T : unmanaged
{
    private readonly int _number;

    internal EntityComponent(int index)
    {
        _number = index + 1;
    }

    public bool IsNone => _number == 0;

    internal int Index => _number - 1;

    internal ulong Bit => IsNone ? 0 : 1UL << Index;
}
