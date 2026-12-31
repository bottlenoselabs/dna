// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct UiLayerOptions
{
    public UiLayerLevel Level { get; init; }

    public bool IsHidden { get; init; }

    public bool IsModal { get; init; }

    public bool IsCancellable { get; init; }

    public bool IsCancelledByBackspace { get; init; }
}
