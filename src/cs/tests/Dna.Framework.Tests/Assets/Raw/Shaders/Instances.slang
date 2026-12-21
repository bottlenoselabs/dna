#include "Dna.slang"

struct Instance
{
    float4 offset;
    float4 color;
};

struct Instances
{
    GpuSpan<float4> corners;
    GpuSpan<Instance> instances;
};

struct Rasterized
{
    float4 position : SV_Position;
    float4 color;
};

DNA_ARGUMENTS(Instances, scene);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    Instance instance = scene.instances[instanceIndex];
    Rasterized rasterized;
    rasterized.position = scene.corners[vertexIndex] + instance.offset;
    rasterized.color = instance.color;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return rasterized.color;
}
