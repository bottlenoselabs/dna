// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct GameUiMenuControlOptions
{
    public StringSpan Hint { get; init; }

    public StringSpan FixedGamepadControl { get; init; }

    public StringSpan FixedGamepadHint { get; init; }
}
