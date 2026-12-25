// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal sealed class CookedAsset
{
    public required string RawPath { get; init; }

    public required string CookedPath { get; init; }

    public required long RawSize { get; init; }

    public required long CookedSize { get; init; }

    public required DateTime? CookedTime { get; init; }

    public required string Hash { get; init; }

    public required string[] Problems { get; init; }
}
