// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class CookOptions
{
    public required string Folder { get; init; }

    public required GpuApi GpuApi { get; init; }

    public required string SlangCompiler { get; init; }

    public required string? DnaAssetsFolder { get; init; }
}
