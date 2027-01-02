#include "Dna.slang"

struct ShapeBlurArguments
{
    Texture2D<float4>.Handle source;
    SamplerState.Handle sampling;
    float2 sourceTextureSize;
    float2 sourceMinimum;
    float2 sourceSize;
    float2 targetSize;
    float2 direction;
    float pixelsPerTexel;
    float deviation;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 texel;
};

static const float deviationsInBlur = 3.5;
static const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(1, 1), float2(0, 0), float2(1, 1), float2(0, 1) };

DNA_ARGUMENTS(ShapeBlurArguments, blur);

float4 sampleSource(float2 texel)
{
    float2 inside = clamp(texel, 0.5, blur.sourceSize - 0.5);
    float2 share = saturate(1 - abs(texel - inside));
    float2 coordinate = (blur.sourceMinimum + inside) / blur.sourceTextureSize;
    return blur.source.SampleLevel(blur.sampling, coordinate, 0) * (share.x * share.y);
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    float2 share = corners[vertexIndex];

    Rasterized rasterized;
    rasterized.position = float4(2 * share.x - 1, 1 - 2 * share.y, 0, 1);
    rasterized.texel = share * blur.targetSize;
    return rasterized;
}

[shader("fragment")]
float4 shrinkFragmentMain(Rasterized rasterized) : SV_Target
{
    float2 first = floor(rasterized.texel) * blur.pixelsPerTexel;
    int samplesAcross = int(blur.pixelsPerTexel) / 2;
    float4 sum = 0;
    for (int y = 0; y < samplesAcross; y++)
    {
        for (int x = 0; x < samplesAcross; x++)
        {
            sum += sampleSource(first + 2 * float2(x, y) + 1);
        }
    }

    return sum / (samplesAcross * samplesAcross);
}

[shader("fragment")]
float4 blurFragmentMain(Rasterized rasterized) : SV_Target
{
    float4 sum = sampleSource(rasterized.texel);
    float weights = 1;
    for (float near = 1; near < deviationsInBlur * blur.deviation; near += 2)
    {
        float2 distances = float2(near, near + 1) / blur.deviation;
        float2 pair = exp(-0.5 * distances * distances);
        float weight = pair.x + pair.y;
        float2 offset = blur.direction * (near + pair.y / weight);
        sum += weight * (sampleSource(rasterized.texel + offset) + sampleSource(rasterized.texel - offset));
        weights += 2 * weight;
    }

    return sum / weights;
}
