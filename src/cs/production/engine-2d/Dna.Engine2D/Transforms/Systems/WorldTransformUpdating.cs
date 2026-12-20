// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct WorldTransformUpdating : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.5);

    private readonly EntityQuery _roots;
    private readonly EntityQuery _hiddenRoots;
    private readonly EntityQuery _children;
    private readonly EntityQuery _hiddenChildren;

    public WorldTransformUpdating(World world)
    {
        var transforms = world.Query<Transform2D, WorldTransform2D>();
        var roots = transforms.Without<ChildOf>();
        var children = transforms.With<ChildOf>();
        _roots = roots.Without<Hidden>();
        _hiddenRoots = roots.With<Hidden>();
        _children = children.Without<Hidden>();
        _hiddenChildren = children.With<Hidden>();
    }

    public void Run(World world)
    {
        ref var run = ref world.Get<WorldTransformRun>();
        run.Number = run.Number == uint.MaxValue ? 1 : run.Number + 1;
        UpdateRoots(_roots, false, run.Number);
        UpdateRoots(_hiddenRoots, true, run.Number);
        UpdateChildren(_children, false, run.Number);
        UpdateChildren(_hiddenChildren, true, run.Number);
    }

    public void Destroy()
    {
    }

    private static void UpdateRoots(
        EntityQuery roots,
        bool isHidden,
        uint runNumber)
    {
        foreach (var table in roots)
        {
            ReadOnlySpan<Transform2D> transforms = table.GetSpan<Transform2D>();
            var worldTransforms = table.GetSpan<WorldTransform2D>();
            for (var row = 0; row < transforms.Length; row++)
            {
                PlaceRoot(
                    transforms[row],
                    isHidden,
                    runNumber,
                    ref worldTransforms[row]);
            }
        }
    }

    private static void UpdateChildren(
        EntityQuery children,
        bool isHidden,
        uint runNumber)
    {
        foreach (var table in children)
        {
            ReadOnlySpan<Transform2D> transforms = table.GetSpan<Transform2D>();
            var worldTransforms = table.GetSpan<WorldTransform2D>();
            var parents = table.GetTargets<ChildOf>();
            for (var row = 0; row < transforms.Length; row++)
            {
                ref var worldTransform = ref worldTransforms[row];
                if (worldTransform.RunNumber == runNumber)
                {
                    continue;
                }

                PlaceChild(
                    transforms[row],
                    parents[row],
                    isHidden,
                    runNumber,
                    ref worldTransform);
            }
        }
    }

    private static void PlaceRoot(
        in Transform2D transform,
        bool isHidden,
        uint runNumber,
        ref WorldTransform2D worldTransform)
    {
        worldTransform.Matrix = transform.Matrix;
        worldTransform.Depth = transform.Depth;
        worldTransform.IsHidden = isHidden;
        worldTransform.RunNumber = runNumber;
    }

    private static void PlaceChild(
        in Transform2D transform,
        Entity parent,
        bool isHidden,
        uint runNumber,
        ref WorldTransform2D worldTransform)
    {
        if (!parent.Has<WorldTransform2D>())
        {
            PlaceRoot(
                transform,
                isHidden,
                runNumber,
                ref worldTransform);
            return;
        }

        worldTransform.RunNumber = runNumber;
        ref var parentWorldTransform = ref parent.Get<WorldTransform2D>();
        if (parentWorldTransform.RunNumber != runNumber && parent.Has<Transform2D>())
        {
            PlaceChild(
                parent.Get<Transform2D>(),
                parent.GetTarget<ChildOf>(),
                parent.Has<Hidden>(),
                runNumber,
                ref parentWorldTransform);
        }

        worldTransform.Matrix = transform.Matrix * parentWorldTransform.Matrix;
        worldTransform.Depth = transform.Depth + parentWorldTransform.Depth;
        worldTransform.IsHidden = isHidden || parentWorldTransform.IsHidden;
    }
}
