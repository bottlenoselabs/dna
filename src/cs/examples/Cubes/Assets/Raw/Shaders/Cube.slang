#include "Dna.slang"

struct CubeVertex
{
    float4 position;
    float4 color;
};

struct Cube
{
    float4x4 modelToScreen;
};

struct CubeScene
{
    GpuSpan<Cube> cubes;
    GpuSpan<CubeVertex> vertices;
};

struct Rasterized
{
    float4 position : SV_Position;
    float4 color;
};

DNA_ARGUMENTS(CubeScene, scene);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    Cube cube = scene.cubes[instanceIndex];
    CubeVertex cubeVertex = scene.vertices[vertexIndex];
    Rasterized rasterized;
    rasterized.position = mul(cube.modelToScreen, cubeVertex.position);
    rasterized.color = cubeVertex.color;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return rasterized.color;
}
