// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct Handle<T>(uint id, uint generation)
    where T : unmanaged
{
    public uint Id { get; } = id;

    public uint Generation { get; } = generation;

    public bool IsNone => Id == 0;
}
