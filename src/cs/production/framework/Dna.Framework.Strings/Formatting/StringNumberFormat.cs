// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct StringNumberFormat(
    StringNumberStyle style,
    int integerDigits,
    int minimumDecimals,
    int maximumDecimals)
{
    public StringNumberStyle Style { get; } = style;

    public int IntegerDigits { get; } = integerDigits;

    public int MinimumDecimals { get; } = minimumDecimals;

    public int MaximumDecimals { get; } = maximumDecimals;
}
