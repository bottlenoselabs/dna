// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct EntityTableColumn
{
    public EntityTableColumnMemory Memory;
    public int Component;
    public int Size;

    public readonly Span<byte> GetRow(int row)
    {
        return Memory.Block.Bytes.Slice(row * Size, Size);
    }
}
