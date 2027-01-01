// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct GameUiMenuSliderOptions
{
    public float Minimum { get; init; }

    public float Maximum { get; init; }

    public float Step { get; init; }

    public StringSpan Unit { get; init; }

    public StringSpan Hint { get; init; }
}
