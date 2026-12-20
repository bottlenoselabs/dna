// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IParallelSystem
{
    static virtual TimeSpan Budget => default;

    static virtual int ProgressesPerRun => 1;

    void Run(
        in EntityTable table,
        int start,
        int end);
}
