// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct WorldTransformUpdating : ISystem
{
    public static float BudgetShare => 0.03f;

    private readonly EntityQuery _roots;
    private readonly EntityQuery _children;

    public WorldTransformUpdating(World world)
    {
        var transforms = world.Query<Transform, WorldTransform>();
        _roots = transforms.Without<ChildOf>();
        _children = transforms.With<ChildOf>();
    }

    public void Run(World world)
    {
        ref var run = ref world.Get<WorldTransformRun>();
        run.Number = run.Number == uint.MaxValue ? 1 : run.Number + 1;
        UpdateRoots(run.Number);
        UpdateChildren(run.Number);
    }

    public void Destroy()
    {
    }

    private static ReadOnlySpan<Parallax> GetParallaxes(in EntityTable table)
    {
        return table.Has<Parallax>() ? table.GetSpan<Parallax>() : default;
    }

    private static void UpdateRoot(
        in Transform transform,
        float cameraShare,
        bool isHidden,
        uint runNumber,
        ref WorldTransform worldTransform)
    {
        worldTransform.Matrix = transform.Matrix;
        worldTransform.Depth = transform.Depth;
        worldTransform.CameraShare = cameraShare;
        worldTransform.IsHidden = isHidden;
        worldTransform.RunNumber = runNumber;
    }

    private static void UpdateChild(
        in Transform transform,
        float cameraShare,
        Entity parent,
        bool isHidden,
        uint runNumber,
        ref WorldTransform worldTransform)
    {
        if (!parent.Has<WorldTransform>())
        {
            UpdateRoot(
                transform,
                cameraShare,
                isHidden,
                runNumber,
                ref worldTransform);
            return;
        }

        worldTransform.RunNumber = runNumber;
        ref var parentWorldTransform = ref parent.Get<WorldTransform>();
        if (parentWorldTransform.RunNumber != runNumber && parent.Has<Transform>())
        {
            UpdateChild(
                parent.Get<Transform>(),
                parent.Has<Parallax>() ? parent.Get<Parallax>().CameraShare : 0,
                parent.GetTarget<ChildOf>(),
                parent.Has<Hidden>(),
                runNumber,
                ref parentWorldTransform);
        }

        worldTransform.Matrix = transform.Matrix * parentWorldTransform.Matrix;
        worldTransform.Depth = transform.Depth + parentWorldTransform.Depth;
        worldTransform.CameraShare = cameraShare + parentWorldTransform.CameraShare;
        worldTransform.IsHidden = isHidden || parentWorldTransform.IsHidden;
    }

    private void UpdateRoots(uint runNumber)
    {
        foreach (var table in _roots)
        {
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            var worldTransforms = table.GetSpan<WorldTransform>();
            var parallaxes = GetParallaxes(table);
            var isHidden = table.Has<Hidden>();
            for (var row = 0; row < transforms.Length; row++)
            {
                UpdateRoot(
                    transforms[row],
                    parallaxes.IsEmpty ? 0 : parallaxes[row].CameraShare,
                    isHidden,
                    runNumber,
                    ref worldTransforms[row]);
            }
        }
    }

    private void UpdateChildren(uint runNumber)
    {
        foreach (var table in _children)
        {
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            var worldTransforms = table.GetSpan<WorldTransform>();
            var parents = table.GetTargets<ChildOf>();
            var parallaxes = GetParallaxes(table);
            var isHidden = table.Has<Hidden>();
            for (var row = 0; row < transforms.Length; row++)
            {
                ref var worldTransform = ref worldTransforms[row];
                if (worldTransform.RunNumber == runNumber)
                {
                    continue;
                }

                UpdateChild(
                    transforms[row],
                    parallaxes.IsEmpty ? 0 : parallaxes[row].CameraShare,
                    parents[row],
                    isHidden,
                    runNumber,
                    ref worldTransform);
            }
        }
    }
}
