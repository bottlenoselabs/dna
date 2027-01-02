// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class GltfAccessor
{
    public int? BufferView { get; init; }

    public int ByteOffset { get; init; }

    public int ComponentType { get; init; }

    public int Count { get; init; }

    public string? Type { get; init; }

    public object? Sparse { get; init; }
}
