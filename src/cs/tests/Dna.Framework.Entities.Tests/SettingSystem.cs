// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct SettingSystem : ISystem
{
    public Entity Entity;

    public readonly void Run(World world)
    {
        _ = Entity.Set(new TestSpeed { Value = 5 });
        Entity.Get<TestSpeed>().Value++;
    }

    public readonly void Destroy()
    {
    }
}
