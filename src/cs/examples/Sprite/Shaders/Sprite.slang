#include "Dna.slang"

struct Sprite
{
    float2 position;
    float2 size;
    float2 screenSize;
    Texture2D<float4>.Handle picture;
    SamplerState.Handle pixelated;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 textureCoordinate;
};

static const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1) };

DNA_ARGUMENTS(Sprite, sprite);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    float2 corner = corners[vertexIndex];
    float2 pixel = sprite.position + corner * sprite.size;
    float2 fractionOfScreen = pixel / sprite.screenSize;

    Rasterized rasterized;
    rasterized.position = float4(fractionOfScreen.x * 2 - 1, 1 - fractionOfScreen.y * 2, 0, 1);
    rasterized.textureCoordinate = corner;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    float4 color = sprite.picture.Sample(sprite.pixelated, rasterized.textureCoordinate);
    if (color.a < 0.5)
    {
        discard;
    }

    return color;
}
