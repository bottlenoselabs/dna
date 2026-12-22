#include "Dna.slang"

struct Glow
{
    Texture2D<float4>.Handle picture;
    Texture2D<float4>.Handle blurredPicture;
    SamplerState.Handle sampling;
    float2 step;
    float leastBrightness;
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
static const float3 brightnessShares = float3(0.2126, 0.7152, 0.0722);

DNA_ARGUMENTS(Glow, glow);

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
float4 brightFragmentMain(Rasterized rasterized) : SV_Target
{
    float3 sum = 0;
    for (int y = 0; y < samplesAcross; y++)
    {
        for (int x = 0; x < samplesAcross; x++)
        {
            float2 fromMiddle = (float2(x, y) + 0.5) / samplesAcross - 0.5;
            float2 textureCoordinate = rasterized.textureCoordinate + fromMiddle * glow.step;
            float3 color = glow.picture.SampleLevel(glow.sampling, textureCoordinate, 0).rgb;
            float brightness = dot(color, brightnessShares);
            sum += color * saturate((brightness - glow.leastBrightness) / (1 - glow.leastBrightness));
        }
    }

    return float4(sum / (samplesAcross * samplesAcross), 1);
}

[shader("fragment")]
float4 blurFragmentMain(Rasterized rasterized) : SV_Target
{
    float3 sum = glow.picture.SampleLevel(glow.sampling, rasterized.textureCoordinate, 0).rgb * blurShares[0];
    for (int i = 1; i < blurSampleCount; i++)
    {
        float2 offset = glow.step * blurOffsets[i];
        sum += glow.picture.SampleLevel(glow.sampling, rasterized.textureCoordinate + offset, 0).rgb * blurShares[i];
        sum += glow.picture.SampleLevel(glow.sampling, rasterized.textureCoordinate - offset, 0).rgb * blurShares[i];
    }

    return float4(sum, 1);
}

[shader("fragment")]
float4 addFragmentMain(Rasterized rasterized) : SV_Target
{
    float4 color = glow.picture.SampleLevel(glow.sampling, rasterized.textureCoordinate, 0);
    float3 blurred = glow.blurredPicture.SampleLevel(glow.sampling, rasterized.textureCoordinate, 0).rgb;
    return float4(color.rgb + blurred * glow.strength, color.a);
}
