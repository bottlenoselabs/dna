// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class MetalFunctions
{
    private const string MetalLibrary = "/System/Library/Frameworks/Metal.framework/Metal";

    [LibraryImport(MetalLibrary, EntryPoint = "MTLCreateSystemDefaultDevice")]
    public static safe partial nint CreateSystemDefaultDevice();
}
