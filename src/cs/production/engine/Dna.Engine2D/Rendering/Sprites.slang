#include "Dna.slang"

struct Sprite
{
    float2 acrossWidth;
    float2 upHeight;
    float2 middle;
    float2 sourceMinimum;
    float2 sourceMaximum;
    float depth;
    float glowShare;
    Texture2D<float4>.Handle picture;
};

struct Sprites
{
    GpuSpan<Sprite> sprites;
    GpuSpan<uint> order;
    float2 cameraPosition;
    float2 worldToScreen;
    SamplerState.Handle sampling;
#if !defined(DNA_GPU_WEBGPU)
    Texture2D<float>.Handle worldDepth;
#endif
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 textureCoordinate;
    nointerpolation uint spriteIndex;
};

static const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1) };

DNA_ARGUMENTS(Sprites, scene);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    uint spriteIndex = scene.order[instanceIndex];
    Sprite sprite = scene.sprites[spriteIndex];
    float2 corner = corners[vertexIndex];
    float2 fromMiddle = corner - 0.5;
    float2 world = sprite.middle + sprite.acrossWidth * fromMiddle.x + sprite.upHeight * fromMiddle.y;
    float2 screen = (world - scene.cameraPosition) * scene.worldToScreen;
    float2 fromTopLeft = float2(corner.x, 1 - corner.y);

    Rasterized rasterized;
    rasterized.position = float4(screen, sprite.depth, 1);
    rasterized.textureCoordinate = lerp(sprite.sourceMinimum, sprite.sourceMaximum, fromTopLeft);
    rasterized.spriteIndex = spriteIndex;
    return rasterized;
}

[shader("fragment")]
float4 cutOutFragmentMain(Rasterized rasterized) : SV_Target
{
    float4 color = scene.sprites[rasterized.spriteIndex].picture.Sample(scene.sampling, rasterized.textureCoordinate);
    if (color.a < 0.5)
    {
        discard;
    }

    return color;
}

[shader("fragment")]
float4 blendedFragmentMain(Rasterized rasterized) : SV_Target
{
    return scene.sprites[rasterized.spriteIndex].picture.Sample(scene.sampling, rasterized.textureCoordinate);
}

#if !defined(DNA_GPU_WEBGPU)

[shader("fragment")]
float4 glowFragmentMain(Rasterized rasterized) : SV_Target
{
    Sprite sprite = scene.sprites[rasterized.spriteIndex];
    float4 color = sprite.picture.Sample(scene.sampling, rasterized.textureCoordinate);
    float worldDepth = scene.worldDepth.Load(int3(int2(rasterized.position.xy), 0));
    bool isHidden = rasterized.position.z < worldDepth;
    if (isHidden)
    {
        discard;
    }

    return float4(color.rgb * sprite.glowShare, color.a);
}

#endif
