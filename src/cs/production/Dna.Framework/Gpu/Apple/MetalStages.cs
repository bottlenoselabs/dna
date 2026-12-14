// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MetalStages
{
    public const nint Vertex = 1;
    public const nint Fragment = 2;
    public const nint Dispatch = 1 << 27;
    public const nint Blit = 1 << 28;
    public const nint ShadersAndCopies = Vertex | Fragment | Dispatch | Blit;
    public const nint AfterDrawing = Fragment | Dispatch | Blit;
}
