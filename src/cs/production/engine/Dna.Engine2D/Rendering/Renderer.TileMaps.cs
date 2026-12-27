// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

public partial struct Renderer
{
    public const int MaximumTileMapCount = 64;

    private const int VerticesPerTile = 6;
    private const long TileMapArgumentsOffset = FramesInFlight * DrawsPerFrame * ArgumentsSize;

    private static Result<GpuRenderPipeline> CreateTileMapPipeline(GpuShader shader, GpuFormat colorFormat)
    {
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = colorFormat,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        return GpuDevice.CreateRenderPipeline(options);
    }

    private static bool TryGetVisibleCells(
        in Matrix3x2 mapToWorld,
        in TileMap tileMap,
        Camera camera,
        out TileMapCells cells)
    {
        cells = default;
        if (!Matrix3x2.Invert(mapToWorld, out var worldToMap))
        {
            return false;
        }

        var toTopRight = camera.Size / 2;
        var toBottomRight = new Vector2(toTopRight.X, -toTopRight.Y);
        var bottomLeft = Vector2.Transform(camera.Position - toTopRight, worldToMap);
        var topRight = Vector2.Transform(camera.Position + toTopRight, worldToMap);
        var topLeft = Vector2.Transform(camera.Position - toBottomRight, worldToMap);
        var bottomRight = Vector2.Transform(camera.Position + toBottomRight, worldToMap);
        var least = Vector2.Min(Vector2.Min(bottomLeft, topRight), Vector2.Min(topLeft, bottomRight)) / tileMap.TileSize;
        var most = Vector2.Max(Vector2.Max(bottomLeft, topRight), Vector2.Max(topLeft, bottomRight)) / tileMap.TileSize;
        var mapCounts = new Vector2(tileMap.ColumnCount, tileMap.RowCount);
        var firstCell = Vector2.Clamp(new Vector2(MathF.Floor(least.X), MathF.Floor(least.Y)), Vector2.Zero, mapCounts);
        var endCell = Vector2.Clamp(new Vector2(MathF.Ceiling(most.X), MathF.Ceiling(most.Y)), Vector2.Zero, mapCounts);
        cells.FirstColumn = (int)firstCell.X;
        cells.FirstRow = (int)firstCell.Y;
        cells.ColumnCount = (int)endCell.X - cells.FirstColumn;
        cells.RowCount = (int)endCell.Y - cells.FirstRow;
        return cells.ColumnCount > 0 && cells.RowCount > 0;
    }

    private void DrawTileMaps(
        GpuCommands commands,
        World world,
        Camera camera,
        float stepFraction,
        long frame)
    {
        Profiler.Begin("Tile maps"u8, budgetShare: 0.012f);
        var firstArgumentsOffset = TileMapArgumentsOffset + (frame * MaximumTileMapCount * ArgumentsSize);
        var tileMapCount = 0;
        foreach (var table in world.Query<WorldTransform, TileMap>())
        {
            ReadOnlySpan<WorldTransform> worldTransforms = table.GetSpan<WorldTransform>();
            ReadOnlySpan<TileMap> tileMaps = table.GetSpan<TileMap>();
            for (var row = 0; row < tileMaps.Length; row++)
            {
                ref readonly var worldTransform = ref worldTransforms[row];
                ref readonly var tileMap = ref tileMaps[row];
                if (worldTransform.IsHidden || !tileMap.IsAlive)
                {
                    continue;
                }

                var matrix = worldTransform.GetDrawnMatrix(stepFraction);
                var cameraOfMap = camera with { Position = camera.Position * (1 - worldTransform.CameraShare) };
                var isSeen = TryGetVisibleCells(
                    matrix,
                    tileMap,
                    cameraOfMap,
                    out var cells);
                if (!isSeen)
                {
                    continue;
                }

                if (tileMapCount == MaximumTileMapCount)
                {
                    LogTileMapsFull();
                    break;
                }

                if (tileMapCount == 0)
                {
                    commands.BindPipeline(_tileMapPipeline);
                }

                var argumentsOffset = firstArgumentsOffset + (tileMapCount * ArgumentsSize);
                WriteTileMapArguments(
                    argumentsOffset,
                    worldTransform,
                    matrix,
                    tileMap,
                    cells,
                    cameraOfMap);
                commands.Draw(_heap.GpuAddressAt(argumentsOffset), VerticesPerTile, cells.ColumnCount * cells.RowCount);
                tileMapCount++;
            }
        }

        Profiler.End();
    }

    private readonly void WriteTileMapArguments(
        long argumentsOffset,
        in WorldTransform worldTransform,
        in Matrix3x2 matrix,
        in TileMap tileMap,
        in TileMapCells cells,
        Camera camera)
    {
        _heap.Get<TileMapArguments>(argumentsOffset) = new TileMapArguments
        {
            Cells = tileMap.CellWords,
            TileSet = tileMap.TileSet,
            Sampler = _sampler.GpuId,
            AcrossTile = new Vector2(matrix.M11, matrix.M12) * tileMap.TileSize.X,
            UpTile = new Vector2(matrix.M21, matrix.M22) * tileMap.TileSize.Y,
            BottomLeft = new Vector2(matrix.M31, matrix.M32),
            CameraPosition = camera.Position,
            WorldToScreen = new Vector2(2) / camera.Size,
            HalfPixelOfTile = tileMap.HalfPixelOfTile,
            ColumnCount = (uint)tileMap.ColumnCount,
            FirstColumn = (uint)cells.FirstColumn,
            FirstRow = (uint)cells.FirstRow,
            VisibleColumnCount = (uint)cells.ColumnCount,
            TileSetColumnCount = (uint)tileMap.TileSetColumnCount,
            TileSetRowCount = (uint)tileMap.TileSetRowCount,
            Depth = DrawKey.GetGpuDepth(worldTransform.Depth)
        };
    }

    private void LogTileMapsFull()
    {
        if (_isTileMapsFullLogged)
        {
            return;
        }

        _isTileMapsFullLogged = true;
        Log.Warning("A Renderer draws {0} tile maps in a frame at most, so it leaves out the rest."u8, MaximumTileMapCount);
    }
}
