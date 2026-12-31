// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct SecondThoughtSystem : ISystem
{
    public SecondThought SecondThought { get; init; }

    public Entity Entity { get; init; }

    public Entity Target { get; init; }

    public void Run(World world)
    {
        switch (SecondThought)
        {
            case SecondThought.RemoveThenSet:
                _ = Entity.Remove<TestSpeed>().Set(new TestSpeed { Value = 2 });
                Entity.Get<TestSpeed>().Value++;
                break;
            case SecondThought.RemoveThenSetThenRemove:
                _ = Entity.Remove<TestSpeed>().Set(new TestSpeed { Value = 2 }).Remove<TestSpeed>();
                break;
            case SecondThought.RemoveThenAdd:
                _ = Entity.Remove<TestSleeping>().Add<TestSleeping>();
                break;
            case SecondThought.SetThenRemove:
                _ = Entity.Set(new TestSpeed { Value = 2 }).Remove<TestSpeed>();
                break;
            case SecondThought.AddThenRemove:
                _ = Entity.Add<TestSleeping>().Remove<TestSleeping>();
                break;
            case SecondThought.AdoptThenRemove:
                _ = Entity.Add<ChildOf>(Target).Remove<ChildOf>();
                break;
            case SecondThought.RemoveThenAdopt:
                _ = Entity.Remove<ChildOf>().Add<ChildOf>(Target);
                break;
            case SecondThought.MakeOfAKindThenRemove:
                var kind = default(EntityKind)
                    .With<TestSpeed>()
                    .With<TestPosition>();
                _ = world.CreateEntity(kind).Remove<TestSpeed>();
                break;
            case SecondThought.DestroyTheTargetThenAdopt:
                Target.Destroy();
                _ = Entity.Add<ChildOf>(Target);
                break;
            case SecondThought.DestroyTheTargetThenLike:
                Target.Destroy();
                _ = Entity.Add<TestLikes>(Target);
                break;
            case SecondThought.AdoptThenDestroyTheTarget:
                _ = Entity.Add<ChildOf>(Target);
                Target.Destroy();
                break;
            case SecondThought.SetThenRemoveThenSet:
                _ = Entity.Set(new TestSpeed { Value = 2 }).Remove<TestSpeed>().Set(new TestSpeed { Value = 3 });
                break;
            case SecondThought.RemoveThenSetAnother:
                _ = Entity.Remove<TestSpeed>();
                _ = Target.Set(new TestSpeed { Value = 2 });
                break;
            case SecondThought.RemoveTwoThenSetOne:
                _ = Entity.Remove<TestSleeping>().Remove<TestSpeed>().Set(new TestSpeed { Value = 2 });
                break;
        }
    }

    public void Destroy()
    {
    }
}
