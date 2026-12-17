#include "Dna.slang"

struct CubeVertex
{
    float4 position;
    float4 color;
};

struct Cube
{
    float4x4 modelToScreen;
    CubeVertex* vertices;
};

struct Rasterized
{
    float4 position : SV_Position;
    float4 color;
};

DNA_ARGUMENTS(Cube, cube);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    CubeVertex cubeVertex = cube.vertices[vertexIndex];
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
