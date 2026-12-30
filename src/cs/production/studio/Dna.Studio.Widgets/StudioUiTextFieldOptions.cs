// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

[PublicAPI]
public readonly ref struct StudioUiTextFieldOptions
{
    public StringSpan Placeholder { get; init; }

    public UiIcon Icon { get; init; }

    public int RowCount { get; init; }
}
