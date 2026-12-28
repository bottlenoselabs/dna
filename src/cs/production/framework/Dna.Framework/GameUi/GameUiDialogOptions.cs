// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct GameUiDialogOptions
{
    public ReadOnlySpan<byte> Cancel { get; init; }

    public bool IsDanger { get; init; }
}
