// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Tools;

[PublicAPI]
public readonly ref struct ChildProgramOptions
{
    public ReadOnlySpan<byte> Input { get; init; }

    public bool IsOutputRead { get; init; }

    public FileWriter ErrorFile { get; init; }
}
