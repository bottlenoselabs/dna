// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

[PublicAPI]
public readonly struct StudioUiBarPart
{
    public float Share { get; init; }

    public StudioUiBarFill Fill { get; init; }
}
