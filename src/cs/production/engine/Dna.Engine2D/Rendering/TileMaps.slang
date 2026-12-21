#include "Dna.slang"

struct TileMap
{
    GpuSpan<uint> cells;
    Texture2D<float4>.Handle tileSet;
    SamplerState.Handle sampling;
    float2 acrossTile;
    float2 upTile;
    float2 bottomLeft;
    float2 cameraPosition;
    float2 worldToScreen;
    float2 halfPixelOfTile;
    uint columnCount;
    uint firstColumn;
    uint firstRow;
    uint visibleColumnCount;
    uint tileSetColumnCount;
    uint tileSetRowCount;
    float depth;
    uint padding;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 fromTopLeftOfTile;
    nointerpolation uint tile;
};

static const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1) };
static const uint cellsPerWord = 2;
static const uint bitsPerCell = 16;
static const uint cellMask = 0xFFFF;
static const uint noTile = 0;

DNA_ARGUMENTS(TileMap, map);

uint getTile(uint column, uint row)
{
    uint cellIndex = row * map.columnCount + column;
    uint word = map.cells[cellIndex / cellsPerWord];
    uint cellInWord = cellIndex % cellsPerWord;
    return (word >> (cellInWord * bitsPerCell)) & cellMask;
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    uint column = map.firstColumn + instanceIndex % map.visibleColumnCount;
    uint row = map.firstRow + instanceIndex / map.visibleColumnCount;
    uint tile = getTile(column, row);
    float2 corner = tile == noTile ? float2(0, 0) : corners[vertexIndex];
    float2 inTiles = float2(column, row) + corner;
    float2 world = map.bottomLeft + map.acrossTile * inTiles.x + map.upTile * inTiles.y;
    float2 screen = (world - map.cameraPosition) * map.worldToScreen;

    Rasterized rasterized;
    rasterized.position = float4(screen, map.depth, 1);
    rasterized.fromTopLeftOfTile = float2(corner.x, 1 - corner.y);
    rasterized.tile = tile;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    uint tileInSet = rasterized.tile - 1;
    float2 tileSetCounts = float2(map.tileSetColumnCount, map.tileSetRowCount);
    float2 topLeftOfTile = float2(tileInSet % map.tileSetColumnCount, tileInSet / map.tileSetColumnCount);
    float2 insideTile = clamp(rasterized.fromTopLeftOfTile, map.halfPixelOfTile, 1 - map.halfPixelOfTile);
    float4 color = map.tileSet.Sample(map.sampling, (topLeftOfTile + insideTile) / tileSetCounts);
    if (color.a < 0.5)
    {
        discard;
    }

    return color;
}
