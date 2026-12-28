// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct GameUiMenuRowOptions
{
    public ReadOnlySpan<byte> Hint { get; init; }

    public bool IsDisabled { get; init; }

    public bool IsDanger { get; init; }

    public bool OpensScreen { get; init; }

    public bool ChangesPicture { get; init; }
}
