// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class GltfBufferView
{
    public int Buffer { get; init; }

    public int ByteOffset { get; init; }

    public int ByteLength { get; init; }

    public int? ByteStride { get; init; }
}
