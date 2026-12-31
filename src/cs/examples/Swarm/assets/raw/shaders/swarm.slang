#include "Dna.slang"

static const float BeeRadius = 0.012;

struct DrawnBee
{
    float4 positionAndBrightness;
};

struct DrawnSwarm
{
    GpuSpan<DrawnBee> bees;
    float2 scale;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 corner;
    float4 color;
};

DNA_ARGUMENTS(DrawnSwarm, swarm);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID, uint beeIndex : SV_InstanceID)
{
    static const float2 corners[6] = { float2(-1, -1), float2(1, -1), float2(-1, 1), float2(-1, 1), float2(1, -1), float2(1, 1) };
    float4 bee = swarm.bees[beeIndex].positionAndBrightness;
    float2 corner = corners[vertexIndex];
    float2 position = (bee.xy + corner * BeeRadius) * swarm.scale * 2;
    Rasterized rasterized;
    rasterized.position = float4(position, bee.z * 0.5, max(bee.z, 0.1));
    rasterized.corner = corner;
    rasterized.color = lerp(float4(0.9, 0.45, 0.05, 0.5), float4(1, 0.95, 0.6, 0.8), bee.w);
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    float alpha = rasterized.color.a * saturate(2 - 2 * length(rasterized.corner));
    return float4(rasterized.color.rgb, alpha);
}
