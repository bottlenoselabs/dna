#include "Dna.slang"

struct SpaceBody
{
    float4 positionAndRadius;
    float4 colorAndKind;
    float4 secondColorAndPattern;
};

struct Space
{
    float4x4 spaceToScreen;
    float4 sunPosition;
    float4 cameraPosition;
    GpuSpan<SpaceBody> bodies;
    GpuSpan<float4> orbits;
    float orbitOpacity;
};

struct Rasterized
{
    float4 position : SV_Position;
    nointerpolation float4 color;
};

static const float pi = 3.14159265358979323846;
static const uint tilesPerEdge = 24;
static const uint segmentsPerOrbit = 192;
static const float2 quadCorners[6] = { float2(0, 0), float2(1, 0), float2(1, 1), float2(0, 0), float2(1, 1), float2(0, 1) };
static const uint sun = 1;
static const uint ice = 3;
static const uint gas = 4;

DNA_ARGUMENTS(Space, space);

float getRandom(int3 corner)
{
    uint hash = uint(corner.x) * 73856093u;
    hash ^= uint(corner.y) * 19349663u;
    hash ^= uint(corner.z) * 83492791u;
    hash ^= hash >> 13;
    hash *= 0x5bd1e995u;
    hash ^= hash >> 15;
    return float(hash & 0xFFFFFFu) / 16777216.0;
}

float getNoise(float3 position)
{
    int3 corner = int3(floor(position));
    float3 inside = position - floor(position);
    float3 blend = inside * inside * (3 - 2 * inside);
    float sum = 0;
    for (int i = 0; i < 8; i++)
    {
        int3 step = int3(i & 1, (i >> 1) & 1, i >> 2);
        float3 weights = lerp(1 - blend, blend, float3(step));
        sum += getRandom(corner + step) * weights.x * weights.y * weights.z;
    }

    return sum;
}

float3 getDirection(uint side, float2 place)
{
    float2 onSide = tan((place * 2 - 1) * pi / 4);
    float3 onCube;
    switch (side)
    {
    case 0: onCube = float3(1, onSide.y, -onSide.x); break;
    case 1: onCube = float3(-1, onSide.y, onSide.x); break;
    case 2: onCube = float3(onSide.x, 1, -onSide.y); break;
    case 3: onCube = float3(onSide.x, -1, onSide.y); break;
    case 4: onCube = float3(onSide.x, onSide.y, 1); break;
    default: onCube = float3(-onSide.x, onSide.y, -1); break;
    }

    return normalize(onCube);
}

float getShareOfSecondColor(uint kind, float3 direction, float pattern)
{
    const float bands = 16;
    float3 offset = float3(pattern * 17.3, pattern * 5.1, pattern * 9.7);
    float coarse = getNoise(direction * 2.5 + offset);
    float fine = getNoise(direction * 7 + offset);
    float noise = coarse * 0.65 + fine * 0.35;
    if (kind == gas)
    {
        return 0.5 + 0.5 * sin((direction.y + noise * 0.15) * bands + pattern);
    }

    if (kind == ice)
    {
        return smoothstep(0.6, 0.8, abs(direction.y) + (noise - 0.5) * 0.5);
    }

    return smoothstep(0.35, 0.65, noise);
}

[shader("vertex")]
Rasterized bodiesVertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    const float nightLight = 0.03;
    SpaceBody body = space.bodies[instanceIndex];
    uint tile = vertexIndex / 6;
    uint tileOfSide = tile % (tilesPerEdge * tilesPerEdge);
    uint side = tile / (tilesPerEdge * tilesPerEdge);
    float2 bottomLeft = float2(tileOfSide % tilesPerEdge, tileOfSide / tilesPerEdge);
    float3 direction = getDirection(side, (bottomLeft + quadCorners[vertexIndex % 6]) / tilesPerEdge);
    float3 middle = getDirection(side, (bottomLeft + 0.5) / tilesPerEdge);

    float3 center = body.positionAndRadius.xyz;
    uint kind = uint(body.colorAndKind.w);
    float share = getShareOfSecondColor(kind, middle, body.secondColorAndPattern.w);
    float3 color = lerp(body.colorAndKind.rgb, body.secondColorAndPattern.rgb, share);
    if (kind != sun)
    {
        float light = saturate(dot(middle, normalize(space.sunPosition.xyz - center)));
        color *= lerp(nightLight, 1, light);
    }

    Rasterized rasterized;
    rasterized.position = mul(space.spaceToScreen, float4(center + direction * body.positionAndRadius.w, 1));
    rasterized.color = float4(color, 1);
    return rasterized;
}

[shader("vertex")]
Rasterized orbitsVertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    const float3 lineColor = float3(0.35, 0.45, 0.65);
    const float halfWidthAtDistanceOfOne = 0.0011;
    float4 orbit = space.orbits[instanceIndex];
    float2 corner = quadCorners[vertexIndex % 6];
    float angle = (vertexIndex / 6 + corner.x) / segmentsPerOrbit * 2 * pi;
    float3 outward = float3(cos(angle), 0, -sin(angle));
    float3 onOrbit = orbit.xyz + outward * orbit.w;
    float3 along = float3(-sin(angle), 0, -cos(angle));
    float3 toCamera = space.cameraPosition.xyz - onOrbit;
    float3 across = normalize(cross(along, toCamera));
    float halfWidth = length(toCamera) * halfWidthAtDistanceOfOne;

    Rasterized rasterized;
    rasterized.position = mul(space.spaceToScreen, float4(onOrbit + across * halfWidth * (corner.y * 2 - 1), 1));
    rasterized.color = float4(lineColor, space.orbitOpacity);
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return rasterized.color;
}
