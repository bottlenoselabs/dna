// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IJobSum<TSum>
    where TSum : unmanaged
{
    void Sum(
        int start,
        int end,
        out TSum sum);

    void Add(
        ref TSum total,
        in TSum batchSum);
}
