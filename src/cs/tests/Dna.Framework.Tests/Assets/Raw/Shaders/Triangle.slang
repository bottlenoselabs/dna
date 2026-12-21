#include "Dna.slang"

struct TriangleVertex
{
    float4 position;
    float4 color;
};

struct Triangle
{
    GpuSpan<TriangleVertex> vertices;
};

struct Rasterized
{
    float4 position : SV_Position;
    float4 color;
};

DNA_ARGUMENTS(Triangle, triangle);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    TriangleVertex triangleVertex = triangle.vertices[vertexIndex];
    Rasterized rasterized;
    rasterized.position = triangleVertex.position;
    rasterized.color = triangleVertex.color;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return rasterized.color;
}
