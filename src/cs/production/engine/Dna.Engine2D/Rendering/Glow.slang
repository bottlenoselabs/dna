#include "Dna.slang"

struct Glow
{
    Texture2D<float4>.Handle image;
    Texture2D<float4>.Handle blurredImage;
    SamplerState.Handle sampling;
    float2 step;
    float strength;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 textureCoordinate;
};

static const int samplesAcross = 4;
static const int blurSampleCount = 5;
static const float blurOffsets[blurSampleCount] = { 0, 1.4584, 3.4040, 5.3518, 7.3029 };
static const float blurShares[blurSampleCount] = { 0.1336, 0.2333, 0.1359, 0.0514, 0.0126 };
static const float brightestExactColor = 0.8;

DNA_ARGUMENTS(Glow, glow);

float3 toneMap(float3 color)
{
    float brightest = max(color.r, max(color.g, color.b));
    if (brightest <= brightestExactColor)
    {
        return color;
    }

    float excess = brightest - brightestExactColor;
    float room = 1 - brightestExactColor;
    float shownBrightest = brightestExactColor + room * (1 - exp(-excess / room));
    float3 shownColor = color * (shownBrightest / brightest);
    float excessShare = excess / (excess + 1);
    float whiteShare = excessShare * excessShare;
    return lerp(shownColor, shownBrightest, whiteShare);
}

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
float4 shrinkFragmentMain(Rasterized rasterized) : SV_Target
{
    float3 sum = 0;
    for (int y = 0; y < samplesAcross; y++)
    {
        for (int x = 0; x < samplesAcross; x++)
        {
            float2 fromMiddle = (float2(x, y) + 0.5) / samplesAcross - 0.5;
            float2 textureCoordinate = rasterized.textureCoordinate + fromMiddle * glow.step;
            sum += glow.image.SampleLevel(glow.sampling, textureCoordinate, 0).rgb;
        }
    }

    return float4(sum / (samplesAcross * samplesAcross), 1);
}

[shader("fragment")]
float4 blurFragmentMain(Rasterized rasterized) : SV_Target
{
    float3 sum = glow.image.SampleLevel(glow.sampling, rasterized.textureCoordinate, 0).rgb * blurShares[0];
    for (int i = 1; i < blurSampleCount; i++)
    {
        float2 offset = glow.step * blurOffsets[i];
        sum += glow.image.SampleLevel(glow.sampling, rasterized.textureCoordinate + offset, 0).rgb * blurShares[i];
        sum += glow.image.SampleLevel(glow.sampling, rasterized.textureCoordinate - offset, 0).rgb * blurShares[i];
    }

    return float4(sum, 1);
}

[shader("fragment")]
float4 addFragmentMain(Rasterized rasterized) : SV_Target
{
    float4 color = glow.image.SampleLevel(glow.sampling, rasterized.textureCoordinate, 0);
    float3 blurred = glow.blurredImage.SampleLevel(glow.sampling, rasterized.textureCoordinate, 0).rgb;
    return float4(toneMap(color.rgb + blurred * glow.strength), color.a);
}
