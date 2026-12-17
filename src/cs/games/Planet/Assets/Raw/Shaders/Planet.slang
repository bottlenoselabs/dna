#include "Dna.slang"

struct PlanetTile
{
    float4 corners[4];
};

struct Globe
{
    float4x4 worldToScreen;
    float4 sunDirection;
    float fractionOfAverageDaylight;
    uint isTemperatureShown;
    PlanetTile* tiles;
    float* heights;
    float* ice;
    float* iceOfDay;
    float* plants;
    float* temperatures;
};

struct Rasterized
{
    float4 position : SV_Position;
    nointerpolation float4 color;
};

static const float pi = 3.14159265358979323846;
static const uint quadCorners[6] = { 0, 1, 2, 0, 2, 3 };

DNA_ARGUMENTS(Globe, globe);

float3 getGroundColor(float height, float plants)
{
    const float3 sea = float3(0.02, 0.13, 0.35);
    const float3 sand = float3(0.6, 0.5, 0.28);
    const float3 dirt = float3(0.42, 0.33, 0.2);
    const float3 rock = float3(0.3, 0.25, 0.2);
    const float3 green = float3(0.08, 0.3, 0.05);
    if (height <= 0)
    {
        return sea;
    }

    float3 bare = height < 0.06 ? sand : lerp(dirt, rock, smoothstep(0.35, 0.7, height));
    return lerp(bare, green, plants);
}

float3 getTemperatureColor(float temperature)
{
    const float3 coldInSrgb = float3(0.1, 0.25, 0.85);
    const float3 freezingInSrgb = float3(0.95, 0.95, 0.95);
    const float3 hotInSrgb = float3(0.85, 0.1, 0.05);
    const float coldest = -30;
    const float hottest = 30;
    const float gamma = 2.2;
    float coldness = saturate(temperature / coldest);
    float hotness = saturate(temperature / hottest);
    float3 colorInSrgb = temperature < 0 ? lerp(freezingInSrgb, coldInSrgb, coldness) : lerp(freezingInSrgb, hotInSrgb, hotness);
    return pow(colorInSrgb, gamma);
}

float getDaylight(float3 normal, float3 sunDirection)
{
    const float brightnessOfAverage = 2.5;
    float sineOfLatitude = normal.y;
    float cosineOfLatitude = length(normal.xz);
    float sineUnderSun = sunDirection.y;
    float cosineUnderSun = length(sunDirection.xz);
    float always = sineOfLatitude * sineUnderSun;
    float atNoon = max(cosineOfLatitude * cosineUnderSun, 1e-6);
    float halfDay = acos(clamp(-always / atNoon, -1.0, 1.0));
    float averageOfDay = (halfDay * always + atNoon * sin(halfDay)) / pi;
    return saturate(averageOfDay * brightnessOfAverage);
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    const uint verticesPerTile = 30;
    const uint verticesPerQuad = 6;
    const float wallBottom = 0.99;
    const float lowestLand = 1.004;
    const float landHeight = 0.09;

    uint tileIndex = vertexIndex / verticesPerTile;
    uint quadIndex = vertexIndex % verticesPerTile / verticesPerQuad;
    uint quadCorner = quadCorners[vertexIndex % verticesPerQuad];
    PlanetTile tile = globe.tiles[tileIndex];
    float height = globe.heights[tileIndex];
    float top = height > 0 ? lowestLand + height * landHeight : 1;
    float3 center = normalize(tile.corners[0].xyz + tile.corners[2].xyz);

    float3 position;
    float3 normal;
    bool isWall = quadIndex > 0;
    if (!isWall)
    {
        position = tile.corners[quadCorner].xyz * top;
        normal = center;
    }
    else
    {
        float3 first = tile.corners[quadIndex - 1].xyz;
        float3 second = tile.corners[quadIndex % 4].xyz;
        bool isFirst = quadCorner == 0 || quadCorner == 3;
        bool isBottom = quadCorner < 2;
        position = (isFirst ? first : second) * (isBottom ? wallBottom : top);
        normal = normalize(first + second - center * 2);
    }

    const float3 snow = float3(0.8, 0.85, 0.9);
    const float nightLight = 0.03;
    const float leastAverageLight = 0.25;
    const float sharpnessOfHorizon = 20;
    const float averageLightOfWalls = 0.8;
    float average = globe.fractionOfAverageDaylight;
    float ice = lerp(globe.ice[tileIndex], globe.iceOfDay[tileIndex], average);
    float3 ground = lerp(getGroundColor(height, globe.plants[tileIndex]), snow, ice);
    float3 sunDirection = globe.sunDirection.xyz;
    float sunAboveHorizon = saturate(dot(center, sunDirection) * sharpnessOfHorizon);
    float now = saturate(dot(normal, sunDirection)) * sunAboveHorizon;
    float averageOfDay = getDaylight(center, sunDirection) * (isWall ? averageLightOfWalls : 1);
    float light = lerp(now, averageOfDay, average);
    float leastLight = lerp(nightLight, leastAverageLight, average);
    float3 color = ground * lerp(leastLight, 1, light);
    if (globe.isTemperatureShown != 0)
    {
        const float lightOfWalls = 0.8;
        float3 temperatureColor = getTemperatureColor(globe.temperatures[tileIndex]);
        color = temperatureColor * (isWall ? lightOfWalls : 1);
    }

    Rasterized rasterized;
    rasterized.position = mul(globe.worldToScreen, float4(position, 1));
    rasterized.color = float4(color, 1);
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return rasterized.color;
}
