#include "Dna.slang"

struct DepthPicture
{
    Texture2D<float>.Handle depth;
};

DNA_ARGUMENTS(DepthPicture, picture);

[shader("vertex")]
float4 vertexMain(uint vertexIndex : SV_VertexID) : SV_Position
{
    float2 corner = float2((vertexIndex << 1) & 2, vertexIndex & 2);
    return float4(corner.x * 2 - 1, 1 - corner.y * 2, 0, 1);
}

[shader("fragment")]
float4 fragmentMain(float4 position : SV_Position) : SV_Target
{
    int2 pixel = int2(position.xy);
    float depth = picture.depth.Load(int3(pixel, 0));
    return float4(depth, 0, 0, 1);
}
