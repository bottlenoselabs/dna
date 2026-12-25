// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Benchmarks.Storage;

[StructLayout(LayoutKind.Sequential)]
internal struct TrialColumn<T>
    where T : unmanaged
{
    public float Value;
}
