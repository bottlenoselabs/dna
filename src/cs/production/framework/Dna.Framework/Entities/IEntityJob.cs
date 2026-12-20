// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface IEntityJob
{
    static virtual TimeSpan Budget => default;

    void Execute(
        in EntityTable table,
        int start,
        int end);
}
