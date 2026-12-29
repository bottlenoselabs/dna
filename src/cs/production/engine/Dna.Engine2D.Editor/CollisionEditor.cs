// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

[PublicAPI]
public static class CollisionEditor
{
    private const float FillAlpha = 0.25f;
    private const float HitSizePerCameraHeight = 0.01f;
    private const float NormalLengthPerCameraHeight = 0.04f;

    private static readonly Vector4 LevelColor = new(0.35f, 0.6f, 1, 1);
    private static readonly Vector4 BoxColor = new(0.3f, 0.9f, 0.45f, 1);
    private static readonly Vector4 PathColor = new(1, 0.85f, 0.2f, 1);
    private static readonly Vector4 HitColor = new(1, 0.3f, 0.3f, 1);
    private static readonly Vector4 HiddenColor = new(0, 0, 0, 1);

    public static void ShowWindow(
        Plugin editor,
        World world,
        ref CollisionOverlay overlay)
    {
        if (!editor.BeginWindow("Collision"u8))
        {
            return;
        }

        EditorUi.IsReadOnly = false;
        _ = EditorUi.Checkbox("Level"u8, ref overlay.IsLevelShown);
        EditorUi.Tooltip("Shows the level's boxes and slopes"u8);
        _ = EditorUi.Checkbox("Boxes"u8, ref overlay.AreBoxesShown);
        EditorUi.Tooltip("Shows each entity's collision box"u8);
        _ = EditorUi.Checkbox("Paths"u8, ref overlay.ArePathsShown);
        EditorUi.Tooltip("Shows how far each collision point moved in the last step"u8);
        _ = EditorUi.Checkbox("Hits"u8, ref overlay.AreHitsShown);
        EditorUi.Tooltip("Shows where the last step's hits are, and their normals"u8);
        _ = EditorUi.Checkbox("Hide the game"u8, ref overlay.IsGameHidden);
        EditorUi.Tooltip("Draws only what collision sees, for a game that checks it"u8);
        EditorUi.Text("{0} boxes"u8, world.Get<CollisionEntities>().Count);
        EditorUi.Text("{0} hits"u8, world.Get<CollisionHits>().Count);
        editor.EndWindow();
    }

    public static void AddOverlay(
        World world,
        Camera camera,
        in CollisionOverlay overlay)
    {
        if (overlay.IsGameHidden)
        {
            HideGame(camera);
        }

        if (overlay.IsLevelShown)
        {
            AddShapes(world.Get<CollisionLevel>().Shapes, LevelColor);
        }

        if (overlay.AreBoxesShown)
        {
            AddShapes(world.Get<CollisionEntities>().Boxes, BoxColor);
        }

        if (overlay.ArePathsShown)
        {
            AddPaths(world);
        }

        if (overlay.AreHitsShown)
        {
            AddHits(world.Get<CollisionHits>().AsSpan(), camera.Size.Y);
        }
    }

    private static void HideGame(Camera camera)
    {
        var area = Aabb.Create(camera.Position, camera.Size / 2);
        var topLeft = new Vector2(area.Minimum.X, area.Maximum.Y);
        var bottomRight = new Vector2(area.Maximum.X, area.Minimum.Y);
        DebugDraw.AddTriangle(
            area.Minimum,
            bottomRight,
            area.Maximum,
            HiddenColor);
        DebugDraw.AddTriangle(
            area.Minimum,
            area.Maximum,
            topLeft,
            HiddenColor);
    }

    private static void AddShapes(ReadOnlySpan<CollisionShape> shapes, Vector4 color)
    {
        Span<Vector2> corners = stackalloc Vector2[4];
        for (var i = 0; i < shapes.Length; i++)
        {
            var cornerCount = GetCorners(shapes[i], corners);
            AddPolygon(corners[..cornerCount], color);
        }
    }

    private static int GetCorners(in CollisionShape shape, Span<Vector2> corners)
    {
        var minimum = shape.Bounds.Minimum;
        var maximum = shape.Bounds.Maximum;
        if (shape.Kind == CollisionShapeKind.TurnedBox)
        {
            var toRight = shape.Across * shape.HalfSize.X;
            var toTop = new Vector2(-shape.Across.Y, shape.Across.X) * shape.HalfSize.Y;
            var center = shape.Center;
            corners[0] = center - toRight - toTop;
            corners[1] = center + toRight - toTop;
            corners[2] = center + toRight + toTop;
            corners[3] = center - toRight + toTop;
            return 4;
        }

        corners[0] = minimum;
        corners[1] = new Vector2(maximum.X, minimum.Y);
        if (shape.Kind == CollisionShapeKind.Slope)
        {
            var isRisingRight = shape.Normal.X < 0;
            corners[2] = isRisingRight ? maximum : new Vector2(minimum.X, maximum.Y);
            return 3;
        }

        corners[2] = maximum;
        corners[3] = new Vector2(minimum.X, maximum.Y);
        return 4;
    }

    internal static void AddPolygon(ReadOnlySpan<Vector2> corners, Vector4 color)
    {
        var fillColor = color with { W = FillAlpha };
        for (var i = 2; i < corners.Length; i++)
        {
            DebugDraw.AddTriangle(
                corners[0],
                corners[i - 1],
                corners[i],
                fillColor);
        }

        for (var i = 0; i < corners.Length; i++)
        {
            var next = corners[(i + 1) % corners.Length];
            DebugDraw.AddLine(corners[i], next, color);
        }
    }

    private static void AddPaths(World world)
    {
        foreach (var table in world.Query<CollisionPoint>())
        {
            ReadOnlySpan<CollisionPoint> points = table.GetSpan<CollisionPoint>();
            for (var row = 0; row < points.Length; row++)
            {
                ref readonly var point = ref points[row];
                if (point.IsPlaced)
                {
                    DebugDraw.AddLine(point.Start, point.Position, PathColor);
                }
            }
        }
    }

    private static void AddHits(ReadOnlySpan<CollisionHit> hits, float cameraHeight)
    {
        var halfSize = new Vector2(cameraHeight * HitSizePerCameraHeight / 2);
        var normalLength = cameraHeight * NormalLengthPerCameraHeight;
        Span<Vector2> corners = stackalloc Vector2[4];
        for (var i = 0; i < hits.Length; i++)
        {
            ref readonly var hit = ref hits[i];
            var box = CollisionShape.CreateBox(Aabb.Create(hit.Position, halfSize));
            var cornerCount = GetCorners(box, corners);
            AddPolygon(corners[..cornerCount], HitColor);
            DebugDraw.AddLine(hit.Position, hit.Position + (hit.Normal * normalLength), HitColor);
        }
    }
}
