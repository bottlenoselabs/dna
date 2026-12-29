#include "Dna.slang"

struct AppReplayViewArguments
{
    Texture2D<float4>.Handle image;
    SamplerState.Handle sampling;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 textureCoordinate;
};

DNA_ARGUMENTS(AppReplayViewArguments, view);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    float2 fromTopLeft = float2(vertexIndex == 1 ? 2 : 0, vertexIndex == 2 ? 2 : 0);

    Rasterized rasterized;
    rasterized.position = float4(fromTopLeft.x * 2 - 1, 1 - fromTopLeft.y * 2, 0, 1);
    rasterized.textureCoordinate = fromTopLeft;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return float4(view.image.SampleLevel(view.sampling, rasterized.textureCoordinate, 0).rgb, 1);
}
