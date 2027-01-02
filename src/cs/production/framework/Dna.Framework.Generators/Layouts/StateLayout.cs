// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Generators;

internal sealed record StateLayout(
    bool IsState,
    string SizeBytes,
    string Ranges,
    string EntityOffsets,
    string Fields,
    string? Problem);
