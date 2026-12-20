// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface ISystem
{
    static virtual TimeSpan Budget => default;

    static virtual int ProgressesPerRun => 1;

    void Run(World world);

    void Destroy();
}
