#include "Dna.slang"

struct Shadow
{
    GpuSpan<float4> casterCorners;
    Texture2D<float>.Handle shadowMap;
    SamplerComparisonState.Handle comparison;
    float receiverDepth;
    float pictureSize;
};

DNA_ARGUMENTS(Shadow, shadow);

[shader("vertex")]
float4 casterMain(uint vertexIndex : SV_VertexID) : SV_Position
{
    return shadow.casterCorners[vertexIndex];
}

[shader("vertex")]
float4 receiverMain(uint vertexIndex : SV_VertexID) : SV_Position
{
    float2 corner = float2((vertexIndex << 1) & 2, vertexIndex & 2);
    return float4(corner.x * 2 - 1, 1 - corner.y * 2, 0, 1);
}

[shader("fragment")]
float4 litMain(float4 position : SV_Position) : SV_Target
{
    float2 coordinate = position.xy / shadow.pictureSize;
    float light = shadow.shadowMap.SampleCmpLevelZero(shadow.comparison, coordinate, shadow.receiverDepth);
    return float4(light, 0, 0, 1);
}
