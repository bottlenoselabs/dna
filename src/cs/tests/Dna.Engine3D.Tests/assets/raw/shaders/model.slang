#include "Dna.slang"

struct ModelVertex
{
    float3 position;
    float3 normal;
    float3 color;
};

struct Scene
{
    GpuSpan<ModelVertex> vertices;
};

struct Rasterized
{
    float4 position : SV_Position;
    nointerpolation float4 color;
};

DNA_ARGUMENTS(Scene, scene);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    ModelVertex modelVertex = scene.vertices[vertexIndex];
    float middle = instanceIndex == 0 ? -0.5 : 0.5;
    Rasterized rasterized;
    rasterized.position = float4(modelVertex.position.x * 0.5 + middle, modelVertex.position.y, 0.5, 1);
    rasterized.color = float4(modelVertex.color * -modelVertex.normal.z, 1);
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return rasterized.color;
}
