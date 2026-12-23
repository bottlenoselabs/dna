// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static class Assets
{
    public static Result<AssetBundle> LoadBundle(ReadOnlySpan<byte> path)
    {
        return Files.LoadBundle(path);
    }
}
