// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct ProgressingSystem : ISystem
{
    public Entity Entity;

    public readonly void Run(World world)
    {
        _ = Entity.Set(default(TestPosition));
        world.Progress();
        world.Get<TestRecord>().IsChangedLater = !Entity.Has<TestPosition>();
    }

    public readonly void Destroy()
    {
    }
}
