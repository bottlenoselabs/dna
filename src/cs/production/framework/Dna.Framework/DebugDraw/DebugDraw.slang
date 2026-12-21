#include "Dna.slang"

struct DebugDrawLine
{
    float3 start;
    float startPadding;
    float3 end;
    float endPadding;
    float4 color;
};

struct DebugDrawTriangle
{
    float3 first;
    float firstPadding;
    float3 second;
    float secondPadding;
    float3 third;
    float thirdPadding;
    float4 color;
};

struct DebugDrawArguments
{
    GpuSpan<DebugDrawLine> lines;
    GpuSpan<DebugDrawTriangle> triangles;
    float4 worldToClipRow1;
    float4 worldToClipRow2;
    float4 worldToClipRow3;
    float4 worldToClipRow4;
    float2 pictureSize;
    float lineWidth;
    float convertsToLinear;
};

struct Rasterized
{
    float4 position : SV_Position;
    nointerpolation float4 color;
};

static const uint verticesPerLine = 6;
static const uint verticesPerTriangle = 3;
static const float2 lineCorners[6] = { float2(0, -1), float2(1, -1), float2(0, 1), float2(0, 1), float2(1, -1), float2(1, 1) };

DNA_ARGUMENTS(DebugDrawArguments, debugDraw);

float4 toClip(float3 world)
{
    return debugDraw.worldToClipRow1 * world.x + debugDraw.worldToClipRow2 * world.y + debugDraw.worldToClipRow3 * world.z + debugDraw.worldToClipRow4;
}

float3 toLinear(float3 srgb)
{
    float3 low = srgb / 12.92;
    float3 high = pow((srgb + 0.055) / 1.055, 2.4);
    return select(srgb <= 0.04045, low, high);
}

float4 toTargetColor(float4 color)
{
    float3 linearColor = toLinear(color.rgb);
    return float4(debugDraw.convertsToLinear != 0 ? linearColor : color.rgb, color.a);
}

[shader("vertex")]
Rasterized lineVertexMain(uint vertexIndex : SV_VertexID)
{
    DebugDrawLine segment = debugDraw.lines[vertexIndex / verticesPerLine];
    float2 corner = lineCorners[vertexIndex % verticesPerLine];
    float4 start = toClip(segment.start);
    float4 end = toClip(segment.end);
    float2 pixelsPerClip = debugDraw.pictureSize / 2;
    float2 startToEnd = (end.xy / end.w - start.xy / start.w) * pixelsPerClip;
    float startToEndLength = length(startToEnd);
    float2 along = startToEndLength > 0 ? startToEnd / startToEndLength : float2(1, 0);
    float2 side = float2(-along.y, along.x);
    float halfWidth = debugDraw.lineWidth / 2;
    float2 offsetPixels = side * corner.y * halfWidth + along * (corner.x * 2 - 1) * halfWidth;
    float4 position = corner.x == 0 ? start : end;
    position.xy += offsetPixels / pixelsPerClip * position.w;

    Rasterized rasterized;
    rasterized.position = position;
    rasterized.color = toTargetColor(segment.color);
    return rasterized;
}

[shader("vertex")]
Rasterized triangleVertexMain(uint vertexIndex : SV_VertexID)
{
    DebugDrawTriangle shape = debugDraw.triangles[vertexIndex / verticesPerTriangle];
    uint corner = vertexIndex % verticesPerTriangle;
    float3 world = corner == 0 ? shape.first : (corner == 1 ? shape.second : shape.third);

    Rasterized rasterized;
    rasterized.position = toClip(world);
    rasterized.color = toTargetColor(shape.color);
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return rasterized.color;
}
