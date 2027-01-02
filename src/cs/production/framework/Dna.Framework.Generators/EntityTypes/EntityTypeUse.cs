// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework.Generators;

internal sealed record EntityTypeUse(
    string Type,
    string Name,
    EntityTypeKind Kind,
    bool HasFields,
    string Inspect,
    string Layout,
    StateLayout State,
    string Access,
    bool IsOwn,
    Location Location);
