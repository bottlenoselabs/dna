#include "Dna.slang"

struct Picture
{
    Texture2D<float4>.Handle texture;
    SamplerState.Handle pixelated;
    float mipmap;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 textureCoordinate;
};

DNA_ARGUMENTS(Picture, picture);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    float2 corner = float2((vertexIndex << 1) & 2, vertexIndex & 2);
    Rasterized rasterized;
    rasterized.position = float4(corner.x * 2 - 1, 1 - corner.y * 2, 0, 1);
    rasterized.textureCoordinate = corner;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return picture.texture.SampleLevel(picture.pixelated, rasterized.textureCoordinate, picture.mipmap);
}
