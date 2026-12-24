// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static partial class Assets
{
    public static bool HasRaw()
    {
        Span<byte> directory = stackalloc byte[Files.MaximumPathLength];
        return Files.ReadCookedAssetsDirectory(directory) > 0;
    }
}
