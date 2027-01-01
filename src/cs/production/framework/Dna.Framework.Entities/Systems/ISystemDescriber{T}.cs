// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public interface ISystemDescriber<T> : IEntityTypeDescriber<T>
    where T : unmanaged
{
    void AddAccess(ref SystemAccess access);
}
