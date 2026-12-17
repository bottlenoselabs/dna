#include "Dna.slang"

struct Numbers
{
    uint* values;
    WTexture2D<float4>.Handle texture;
    uint count;
    uint added;
};

static const float2 corners[3] = { float2(-1, -1), float2(3, -1), float2(-1, 3) };

DNA_ARGUMENTS(Numbers, numbers);

[shader("compute")]
[numthreads(dnaGroupWidth, dnaGroupHeight, 1)]
void add(uint3 threadPosition : SV_DispatchThreadID)
{
    uint index = threadPosition.x;
    if (index < numbers.count)
    {
        numbers.values[index] = numbers.values[index] * 2 + numbers.added;
    }
}

[shader("compute")]
[numthreads(dnaGroupWidth, dnaGroupHeight, 1)]
void countRuns(uint3 threadPosition : SV_DispatchThreadID)
{
    uint index = threadPosition.x;
    numbers.values[index] = index + 1;
}

[shader("compute")]
[numthreads(dnaGroupWidth, dnaGroupHeight, 1)]
void paint(uint3 threadPosition : SV_DispatchThreadID)
{
    uint2 position = threadPosition.xy;
    uint width;
    uint height;
    numbers.texture.GetDimensions(width, height);
    if (position.x < width && position.y < height)
    {
        float2 color = float2(position) / 255;
        numbers.texture.Store(position, float4(color, 0, 1));
    }
}

[shader("compute")]
[numthreads(dnaGroupWidth, dnaGroupHeight, 1)]
void makeTriangle(uint3 threadPosition : SV_DispatchThreadID)
{
    uint index = threadPosition.x;
    float4* vertices = (float4*)numbers.values;
    vertices[index * 2] = float4(corners[index], 0, 1);
    vertices[index * 2 + 1] = float4(1);
}

[shader("vertex")]
float4 vertexMain(uint index : SV_VertexID) : SV_Position
{
    return float4(index);
}
