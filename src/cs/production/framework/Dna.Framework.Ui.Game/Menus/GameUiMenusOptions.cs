// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct GameUiMenusOptions
{
    public StringSpan Name { get; init; }

    public StringSpan Version { get; init; }

    public StringSpan QuitText { get; init; }

    public bool QuitsToDesktop { get; init; }

    public bool HasMultiplayer { get; init; }

    public ushort HostPort { get; init; }
}
