// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

[PublicAPI]
public readonly struct StudioUiPanelOptions
{
    public bool IsCollapsible { get; init; }

    public bool IsCollapsedAtFirst { get; init; }

    public bool IsPadded { get; init; }
}
