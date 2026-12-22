// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[InlineArray(SizeBytes)]
internal struct LogText
{
    public const int SizeBytes = 32 * 1024;

    private byte _first;
}
