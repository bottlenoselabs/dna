#include "Dna.slang"

struct PlanetTile
{
    float4 corners[4];
};

struct PlanetNeighbors
{
    uint left;
    uint right;
    uint below;
    uint above;
};

struct ModelVertex
{
    float3 position;
    float3 normal;
    float3 color;
};

struct Globe
{
    float4x4 worldToScreen;
    float4 sunDirection;
    float fractionOfAverageDaylight;
    uint isTemperatureShown;
    GpuSpan<PlanetTile> tiles;
    GpuSpan<float> heights;
    GpuSpan<float> ice;
    GpuSpan<float> iceOfDay;
    GpuSpan<float> plants;
    GpuSpan<float> temperatures;
    GpuSpan<PlanetNeighbors> neighbors;
    GpuSpan<float> clouds;
    GpuSpan<float> cloudsOfDay;
    GpuSpan<float4> winds;
    GpuSpan<float4> grazers;
    GpuSpan<ModelVertex> grazerVertices;
    float cloudDriftDays;
    uint firstHungryGrazer;
    uint firstHunter;
    uint firstDot;
};

struct Rasterized
{
    float4 position : SV_Position;
    nointerpolation float4 color;
};

struct RasterizedCloud
{
    float4 position : SV_Position;
    float3 direction;
    float3 wind;
    float cover;
    float brightness;
};

struct RasterizedArrow
{
    float4 position : SV_Position;
};

struct RasterizedDot
{
    float4 position : SV_Position;
    nointerpolation float brightness;
    nointerpolation uint kind;
};

static const float pi = 3.14159265358979323846;
static const uint quadCorners[6] = { 0, 1, 2, 0, 2, 3 };
static const float3 hungryColor = float3(0.9, 0.25, 0.15);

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

float getBrightness(float3 normal, float3 center, float averageLightOfDay)
{
    const float nightLight = 0.03;
    const float leastAverageLight = 0.25;
    const float sharpnessOfHorizon = 20;
    float average = globe.fractionOfAverageDaylight;
    float3 sunDirection = globe.sunDirection.xyz;
    float sunAboveHorizon = saturate(dot(center, sunDirection) * sharpnessOfHorizon);
    float now = saturate(dot(normal, sunDirection)) * sunAboveHorizon;
    float averageOfDay = getDaylight(center, sunDirection) * averageLightOfDay;
    float light = lerp(now, averageOfDay, average);
    float leastLight = lerp(nightLight, leastAverageLight, average);
    return lerp(leastLight, 1, light);
}

float getCloudsOfCell(uint cell)
{
    return lerp(globe.clouds[cell], globe.cloudsOfDay[cell], globe.fractionOfAverageDaylight);
}

float getCloudsAtCorner(uint cell, uint corner)
{
    PlanetNeighbors neighbors = globe.neighbors[cell];
    bool isLeft = corner == 0 || corner == 3;
    bool isBelow = corner < 2;
    uint sideways = isLeft ? neighbors.left : neighbors.right;
    uint upOrDown = isBelow ? neighbors.below : neighbors.above;
    float sum = getCloudsOfCell(cell) + getCloudsOfCell(sideways) + getCloudsOfCell(upOrDown);
    return sum / 3;
}

float3 getWindAtCorner(uint cell, uint corner)
{
    PlanetNeighbors neighbors = globe.neighbors[cell];
    bool isLeft = corner == 0 || corner == 3;
    bool isBelow = corner < 2;
    uint sideways = isLeft ? neighbors.left : neighbors.right;
    uint upOrDown = isBelow ? neighbors.below : neighbors.above;
    float3 sum = globe.winds[cell].xyz + globe.winds[sideways].xyz + globe.winds[upOrDown].xyz;
    return sum / 3;
}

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

float getValueNoise(float3 position)
{
    int3 corner = int3(floor(position));
    float3 inside = position - floor(position);
    float3 blend = inside * inside * (3 - 2 * inside);
    float bottomFront = lerp(getRandom(corner), getRandom(corner + int3(1, 0, 0)), blend.x);
    float bottomBack = lerp(getRandom(corner + int3(0, 0, 1)), getRandom(corner + int3(1, 0, 1)), blend.x);
    float topFront = lerp(getRandom(corner + int3(0, 1, 0)), getRandom(corner + int3(1, 1, 0)), blend.x);
    float topBack = lerp(getRandom(corner + int3(0, 1, 1)), getRandom(corner + int3(1, 1, 1)), blend.x);
    float bottom = lerp(bottomFront, bottomBack, blend.z);
    float top = lerp(topFront, topBack, blend.z);
    return lerp(bottom, top, blend.y);
}

float getCloudPattern(float3 direction, float3 offset)
{
    const float firstSize = 12;
    const uint octaveCount = 4;
    float size = firstSize;
    float weight = 1;
    float sum = 0;
    float weights = 0;
    for (uint octave = 0; octave < octaveCount; octave++)
    {
        sum += getValueNoise(direction * size + offset) * weight;
        weights += weight;
        size *= 2;
        weight /= 2;
    }

    return sum / weights;
}

float getDriftingCloudPattern(float3 direction, float3 wind)
{
    const float daysPerDrift = 2;
    const float3 secondOffset = float3(17.3, 10.4, 5.2);
    float phase = frac(globe.cloudDriftDays / daysPerDrift);
    float secondPhase = frac(phase + 0.5);
    float3 firstFrom = normalize(direction - wind * (phase * daysPerDrift));
    float3 secondFrom = normalize(direction - wind * (secondPhase * daysPerDrift));
    float first = getCloudPattern(firstFrom, float3(0, 0, 0));
    float second = getCloudPattern(secondFrom, secondOffset);
    float weightOfSecond = abs(phase * 2 - 1);
    float blended = lerp(first, second, weightOfSecond);
    float spreadOfBlend = sqrt(weightOfSecond * weightOfSecond + (1 - weightOfSecond) * (1 - weightOfSecond));
    return 0.5 + (blended - 0.5) / spreadOfBlend;
}

float getShareBelow(float pattern)
{
    const float lowest = 0.25;
    const float highest = 0.75;
    return smoothstep(lowest, highest, pattern);
}

float getHeightOfGround(float height)
{
    const float lowestLand = 1.004;
    const float landHeight = 0.09;
    return lowestLand + height * landHeight;
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    const uint verticesPerTile = 30;
    const uint verticesPerQuad = 6;
    const float wallBottom = 0.99;

    uint tileIndex = vertexIndex / verticesPerTile;
    uint quadIndex = vertexIndex % verticesPerTile / verticesPerQuad;
    uint quadCorner = quadCorners[vertexIndex % verticesPerQuad];
    PlanetTile tile = globe.tiles[tileIndex];
    float height = globe.heights[tileIndex];
    float top = height > 0 ? getHeightOfGround(height) : 1;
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
    const float averageLightOfWalls = 0.8;
    float ice = lerp(globe.ice[tileIndex], globe.iceOfDay[tileIndex], globe.fractionOfAverageDaylight);
    float3 ground = lerp(getGroundColor(height, globe.plants[tileIndex]), snow, ice);
    float brightness = getBrightness(normal, center, isWall ? averageLightOfWalls : 1);
    float3 color = ground * brightness;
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

[shader("vertex")]
RasterizedCloud cloudsVertexMain(uint vertexIndex : SV_VertexID)
{
    const uint verticesPerCloud = 6;
    const float height = 1.1;

    uint tileIndex = vertexIndex / verticesPerCloud;
    uint corner = quadCorners[vertexIndex % verticesPerCloud];
    float3 direction = globe.tiles[tileIndex].corners[corner].xyz;

    RasterizedCloud rasterized;
    rasterized.position = mul(globe.worldToScreen, float4(direction * height, 1));
    rasterized.direction = direction;
    rasterized.wind = getWindAtCorner(tileIndex, corner);
    rasterized.cover = getCloudsAtCorner(tileIndex, corner);
    rasterized.brightness = getBrightness(direction, direction, 1);
    return rasterized;
}

[shader("fragment")]
float4 cloudsFragmentMain(RasterizedCloud rasterized) : SV_Target
{
    const float3 cloud = float3(0.9, 0.9, 0.9);
    float shareBelow = getShareBelow(getDriftingCloudPattern(normalize(rasterized.direction), rasterized.wind));
    float coverAbove = rasterized.cover - shareBelow;
    float coverPerPixel = max(fwidth(coverAbove), 1e-6);
    float opacity = saturate(coverAbove / coverPerPixel + 0.5);
    if (rasterized.cover <= 0 || opacity <= 0)
    {
        discard;
    }

    return float4(cloud * rasterized.brightness, opacity);
}

[shader("vertex")]
RasterizedArrow windVertexMain(uint vertexIndex : SV_VertexID)
{
    const uint verticesPerArrow = 9;
    const uint cellsPerEdge = 64;
    const uint cellsBetweenArrows = 4;
    const uint arrowsPerEdge = cellsPerEdge / cellsBetweenArrows;
    const float height = 1.115;
    const float halfWidthOfShaft = 0.003;
    const float halfWidthOfHead = 0.009;
    const float shareOfShaft = 0.6;

    uint arrowIndex = vertexIndex / verticesPerArrow;
    uint vertexOfArrow = vertexIndex % verticesPerArrow;
    uint side = arrowIndex / (arrowsPerEdge * arrowsPerEdge);
    uint arrowOfSide = arrowIndex % (arrowsPerEdge * arrowsPerEdge);
    uint row = arrowOfSide / arrowsPerEdge * cellsBetweenArrows + cellsBetweenArrows / 2;
    uint column = arrowOfSide % arrowsPerEdge * cellsBetweenArrows + cellsBetweenArrows / 2;
    uint cell = (side * cellsPerEdge + row) * cellsPerEdge + column;

    PlanetTile tile = globe.tiles[cell];
    float3 center = normalize(tile.corners[0].xyz + tile.corners[2].xyz);
    float3 aDayOfWind = globe.winds[cell].xyz;
    float speed = length(aDayOfWind);
    float3 along = speed > 1e-6 ? aDayOfWind / speed : float3(0, 0, 0);
    float3 across = speed > 1e-6 ? normalize(cross(center, along)) : float3(0, 0, 0);
    float3 tail = center - aDayOfWind * 0.5;
    float3 neck = tail + aDayOfWind * shareOfShaft;
    float3 tip = center + aDayOfWind * 0.5;

    float3 shaft[6] = {
        tail - across * halfWidthOfShaft,
        tail + across * halfWidthOfShaft,
        neck + across * halfWidthOfShaft,
        tail - across * halfWidthOfShaft,
        neck + across * halfWidthOfShaft,
        neck - across * halfWidthOfShaft
    };
    float3 head[3] = {
        neck - across * halfWidthOfHead,
        neck + across * halfWidthOfHead,
        tip
    };
    float3 position = vertexOfArrow < 6 ? shaft[vertexOfArrow] : head[vertexOfArrow - 6];

    RasterizedArrow rasterized;
    rasterized.position = mul(globe.worldToScreen, float4(normalize(position) * height, 1));
    return rasterized;
}

[shader("fragment")]
float4 windFragmentMain(RasterizedArrow rasterized) : SV_Target
{
    const float3 arrow = float3(1.0, 0.3, 0.0);
    return float4(arrow, 1);
}

float3 getAcross(float3 up)
{
    float3 notUp = abs(up.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0);
    return normalize(cross(up, notUp));
}

float getHeading(float3 place)
{
    uint mixed = asuint(place.x) * 0x9E3779B1 ^ asuint(place.y) * 0x85EBCA77 ^ asuint(place.z) * 0xC2B2AE3D;
    uint fractionOfTurn = (mixed ^ mixed >> 15) & 0xFFFF;
    return fractionOfTurn * 2 * pi / 0x10000;
}

[shader("vertex")]
RasterizedDot dotsVertexMain(uint vertexIndex : SV_VertexID)
{
    const uint verticesPerDot = 6;
    const float aboveGround = 0.002;
    const float grazerHalfWidth = 0.005;
    const float hunterHalfWidth = 0.008;
    const float2 cornerOffsets[4] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, 1) };

    uint animalIndex = globe.firstDot + vertexIndex / verticesPerDot;
    uint kind = animalIndex >= globe.firstHunter ? 2 : (animalIndex >= globe.firstHungryGrazer ? 1 : 0);
    float halfWidth = kind == 2 ? hunterHalfWidth : grazerHalfWidth;
    uint corner = quadCorners[vertexIndex % verticesPerDot];
    float4 animal = globe.grazers[animalIndex];
    float3 up = animal.xyz;
    float3 across = getAcross(up);
    float3 along = cross(up, across);
    float2 offset = cornerOffsets[corner] * halfWidth;
    float3 position = up * (getHeightOfGround(animal.w) + aboveGround) + across * offset.x + along * offset.y;

    RasterizedDot rasterized;
    rasterized.position = mul(globe.worldToScreen, float4(position, 1));
    rasterized.brightness = getBrightness(up, up, 1);
    rasterized.kind = kind;
    return rasterized;
}

[shader("fragment")]
float4 dotsFragmentMain(RasterizedDot rasterized) : SV_Target
{
    const float3 fed = float3(0.95, 0.85, 0.6);
    const float3 hunter = float3(0.25, 0.15, 0.35);
    float3 animal = rasterized.kind == 2 ? hunter : (rasterized.kind == 1 ? hungryColor : fed);
    return float4(animal * rasterized.brightness, 1);
}

[shader("vertex")]
Rasterized modelsVertexMain(uint vertexIndex : SV_VertexID, uint grazerIndex : SV_InstanceID)
{
    const float grazerScale = 0.012;
    const float shareOfHungryColor = 0.5;
    const float averageLightFromBelow = 0.5;

    ModelVertex modelVertex = globe.grazerVertices[vertexIndex];
    float4 grazer = globe.grazers[grazerIndex];
    float3 up = grazer.xyz;
    float3 across = getAcross(up);
    float heading = getHeading(up);
    float3 forward = across * cos(heading) + cross(up, across) * sin(heading);
    float3x3 planetToModel = float3x3(cross(forward, up), up, -forward);
    float3 groundToVertex = mul(modelVertex.position, planetToModel) * grazerScale;
    float3 position = up * getHeightOfGround(grazer.w) + groundToVertex;
    float3 normal = mul(modelVertex.normal, planetToModel);

    bool isHungry = grazerIndex >= globe.firstHungryGrazer;
    float3 color = isHungry ? lerp(modelVertex.color, hungryColor, shareOfHungryColor) : modelVertex.color;
    float averageLight = lerp(averageLightFromBelow, 1, modelVertex.normal.y * 0.5 + 0.5);

    Rasterized rasterized;
    rasterized.position = mul(globe.worldToScreen, float4(position, 1));
    rasterized.color = float4(color * getBrightness(normal, up, averageLight), 1);
    return rasterized;
}
