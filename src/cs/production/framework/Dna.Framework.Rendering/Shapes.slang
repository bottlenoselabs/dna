#include "Dna.slang"

struct Shape
{
    float2 center;
    float2 halfSize;
    float2 clipMinimum;
    float2 clipMaximum;
    float4 cornerRadii;
    float4 cell;
    Texture2D<float4>.Handle image;
    float2 right;
    float borderWidth;
    float outsetPixels;
    uint widthUnit;
    int planeIndex;
    int ringSlice;
    uint kind;
    float distanceRange;
    float deviation;
    uint color;
    uint borderColor;
    float hue;
    uint padding;
};

struct ShapePlaneAxes
{
    float4 right;
    float4 up;
    float4 origin;
};

struct ShapeArguments
{
    GpuSpan<Shape> shapes;
    GpuSpan<ShapePlaneAxes> planes;
    float4 worldToClipRow1;
    float4 worldToClipRow2;
    float4 worldToClipRow3;
    float4 worldToClipRow4;
    SamplerState.Handle sampling;
    float2 imageSize;
    float convertsToLinear;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 fromCenter;
    nointerpolation float2 halfSize;
    nointerpolation float4 cornerRadii;
    nointerpolation float outsetPixels;
    nointerpolation float4 color;
    nointerpolation float4 borderColor;
    nointerpolation float borderWidth;
    nointerpolation uint widthUnit;
    nointerpolation float4 cell;
    nointerpolation uint kind;
    nointerpolation float distanceRange;
    nointerpolation float deviation;
    nointerpolation float darkness;
    nointerpolation uint shapeIndex;
};

struct Edge
{
    float distance;
    float2 outward;
};

static const uint rectangleKind = 0;
static const uint symbolKind = 1;
static const uint shadowKind = 2;
static const uint imageKind = 3;
static const uint colorSquareKind = 4;
static const uint hueStripKind = 5;
static const uint pixelsUnit = 0;
static const float brightestDarkText = 0.5;
static const float deviationsInShadow = 3;
static const float fadePixels = 1;
static const float smallest = 1e-20;
static const float smallestDepth = 1e-5;
static const float smallestSlant = 0.01;
static const float pi = 3.14159265358979323846;
static const float slicesPerRing = 16;
static const float ringFadePixels = 2;
static const float2 corners[6] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(-1, 1) };

DNA_ARGUMENTS(ShapeArguments, drawing);

float4 toClip(float4 world)
{
    return drawing.worldToClipRow1 * world.x + drawing.worldToClipRow2 * world.y + drawing.worldToClipRow3 * world.z + drawing.worldToClipRow4 * world.w;
}

float3 toLinear(float3 srgb)
{
    float3 low = srgb / 12.92;
    float3 high = pow((srgb + 0.055) / 1.055, 2.4);
    return select(srgb <= 0.04045, low, high);
}

float3 toSrgb(float3 linearColor)
{
    float3 low = linearColor * 12.92;
    float3 high = 1.055 * pow(linearColor, 1 / 2.4) - 0.055;
    return select(linearColor <= 0.0031308, low, high);
}

float4 toTargetColor(float4 color)
{
    float3 linearColor = toLinear(color.rgb);
    return float4(drawing.convertsToLinear != 0 ? linearColor : color.rgb, color.a);
}

float2 getPixelsPerUnit(float4 position, float4 axis)
{
    float depth = max(abs(position.w), smallestDepth) * (position.w < 0 ? -1 : 1);
    float2 movement = axis.xy * depth - position.xy * axis.w;
    return movement / (depth * depth) * drawing.imageSize / 2;
}

float2 getUnitsPerPixel(float4 position, float4 right, float4 up, float leastSlant)
{
    float2 alongRight = getPixelsPerUnit(position, right);
    float2 alongUp = getPixelsPerUnit(position, up);
    float2 lengths = float2(length(alongRight), length(alongUp));
    float area = abs(alongRight.x * alongUp.y - alongRight.y * alongUp.x);
    float smallestArea = max(lengths.x * lengths.y * leastSlant, smallest);
    return lengths.yx / max(area, smallestArea);
}

float2 getDirection(float slice)
{
    float angle = slice / slicesPerRing * 2 * pi;
    return float2(cos(angle), sin(angle));
}

float getUnitsPerPixelAcrossRing(float2 outward, float radius, float4 center, float4 right, float4 up, float leastSlant)
{
    float4 outwardAxis = right * outward.x + up * outward.y;
    float4 alongAxis = up * outward.x - right * outward.y;
    return getUnitsPerPixel(center + outwardAxis * radius, outwardAxis, alongAxis, leastSlant).x;
}

float getInnerRadius(Shape shape, float4 center, float4 right, float4 up)
{
    float radius = shape.halfSize.x;
    float unitsPerPixel = 0;
    for (uint slice = 0; slice < slicesPerRing; slice++)
    {
        unitsPerPixel = max(unitsPerPixel, getUnitsPerPixelAcrossRing(getDirection(slice), radius, center, right, up, 0));
    }

    float borderUnits = shape.widthUnit == pixelsUnit ? shape.borderWidth * unitsPerPixel : shape.borderWidth;
    return max(radius - borderUnits - unitsPerPixel * ringFadePixels, 0);
}

float2 getRingCorner(Shape shape, float2 corner, float4 center, float4 right, float4 up)
{
    float2 outward = getDirection(shape.ringSlice - 0.5 + corner.x / 2);
    if (corner.y < 0)
    {
        return outward * getInnerRadius(shape, center, right, up);
    }

    float radius = shape.halfSize.x;
    float unitsPerPixel = getUnitsPerPixelAcrossRing(outward, radius, center, right, up, smallestSlant);
    return outward * (radius + unitsPerPixel * ringFadePixels) / cos(pi / slicesPerRing);
}

Edge getEdge(float2 fromCenter, float2 halfSize, float4 cornerRadii)
{
    float2 leftAndRight = fromCenter.y < 0 ? cornerRadii.xy : cornerRadii.wz;
    float cornerRadius = fromCenter.x < 0 ? leftAndRight.x : leftAndRight.y;
    float2 pastCorner = abs(fromCenter) - halfSize + cornerRadius;
    float2 outside = max(pastCorner, 0);
    float outsideLength = length(outside);
    float2 nearestSide = pastCorner.x > pastCorner.y ? float2(1, 0) : float2(0, 1);
    float2 outward = outsideLength > 0 ? outside / outsideLength : nearestSide;

    Edge edge;
    edge.distance = outsideLength + min(max(pastCorner.x, pastCorner.y), 0) - cornerRadius;
    edge.outward = outward * select(fromCenter < 0, -1, 1);
    return edge;
}

float getDarkness(float3 srgb)
{
    float brightness = dot(srgb, float3(0.2126, 0.7152, 0.0722));
    return drawing.convertsToLinear != 0 ? saturate(1 - brightness / brightestDarkText) : 0;
}

float getInkedShare(float coverage, float darkness)
{
    float coverageOnLight = 1 - toLinear(1 - coverage).r;
    return lerp(coverage, coverageOnLight, darkness);
}

float getMiddle(float3 values)
{
    float smallerOfTwo = min(values.r, values.g);
    float largerOfTwo = max(values.r, values.g);
    return max(smallerOfTwo, min(largerOfTwo, values.b));
}

float getSymbolCoverage(Rasterized rasterized, float2 share, float unitsPerPixel)
{
    float2 coordinate = lerp(rasterized.cell.xy, rasterized.cell.zw, share);
    float3 distances = drawing.shapes[rasterized.shapeIndex].image.SampleLevel(drawing.sampling, coordinate, 0).rgb;
    float unitsInside = (getMiddle(distances) - 0.5) * rasterized.distanceRange;
    return saturate(0.5 + unitsInside / unitsPerPixel);
}

float2 getBellCurveShareBelow(float2 deviations)
{
    float2 distance = abs(deviations) / sqrt(2.0);
    float2 series = 1 + distance * (0.278393 + distance * (0.230389 + distance * (0.000972 + distance * 0.078108)));
    float2 seriesSquared = series * series;
    float2 shareBeyond = 0.5 / (seriesSquared * seriesSquared);
    return select(deviations < 0, shareBeyond, 1 - shareBeyond);
}

float getShadowCoverage(float2 fromCenter, float2 halfSize, float deviation)
{
    float2 shareAfterStart = getBellCurveShareBelow((fromCenter + halfSize) / deviation);
    float2 shareAfterEnd = getBellCurveShareBelow((fromCenter - halfSize) / deviation);
    float2 shareInShape = shareAfterStart - shareAfterEnd;
    return shareInShape.x * shareInShape.y;
}

float3 getHue(float hue)
{
    float3 fromEachPrimary = abs(frac(hue + float3(0, 2.0 / 3, 1.0 / 3)) * 6 - 3);
    return saturate(fromEachPrimary - 1);
}

float3 getGradientColor(Rasterized rasterized)
{
    float2 gradientHalfSize = rasterized.halfSize - rasterized.borderWidth;
    float2 share = saturate(rasterized.fromCenter / (2 * gradientHalfSize) + 0.5);
    if (rasterized.kind == hueStripKind)
    {
        return toTargetColor(float4(getHue(share.x), 1)).rgb;
    }

    float3 brightest = lerp(1, getHue(drawing.shapes[rasterized.shapeIndex].hue), share.x);
    return toTargetColor(float4(brightest * (1 - share.y), 1)).rgb;
}

float4 getImageColor(uint shapeIndex, float2 share)
{
    float3 linearColor = drawing.shapes[shapeIndex].image.SampleLevel(drawing.sampling, share, 0).rgb;
    return float4(drawing.convertsToLinear != 0 ? linearColor : toSrgb(linearColor), 1);
}

bool isAwayFromEdges(Rasterized rasterized, float mostUnitsPerPixel)
{
    float4 radii = rasterized.cornerRadii;
    float largestRadius = max(max(radii.x, radii.y), max(radii.z, radii.w));
    float borderUnits = rasterized.widthUnit == pixelsUnit ? rasterized.borderWidth * mostUnitsPerPixel : rasterized.borderWidth;
    float2 toSides = rasterized.halfSize - abs(rasterized.fromCenter);
    return min(toSides.x, toSides.y) > max(largestRadius, borderUnits) + mostUnitsPerPixel;
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    Shape shape = drawing.shapes[instanceIndex];
    ShapePlaneAxes plane = drawing.planes[shape.planeIndex];
    float4 planeRight = toClip(plane.right);
    float4 planeUp = toClip(plane.up);
    float4 center = toClip(plane.origin) + planeRight * shape.center.x + planeUp * shape.center.y;
    float4 right = planeRight * shape.right.x + planeUp * shape.right.y;
    float4 up = planeUp * shape.right.x - planeRight * shape.right.y;

    float2 corner = corners[vertexIndex];
    float2 fromCenter = corner * shape.halfSize;
    if (shape.ringSlice > 0)
    {
        fromCenter = getRingCorner(shape, corner, center, right, up);
    }
    else if (shape.kind == shadowKind)
    {
        fromCenter += corner * shape.deviation * deviationsInShadow;
    }
    else if (shape.kind != symbolKind && shape.kind != imageKind)
    {
        float4 shapeCorner = center + right * fromCenter.x + up * fromCenter.y;
        fromCenter += corner * getUnitsPerPixel(shapeCorner, right, up, smallestSlant) * (shape.outsetPixels + fadePixels);
    }

    fromCenter = clamp(fromCenter, shape.clipMinimum - shape.center, shape.clipMaximum - shape.center);

    float4 color = unpackUnorm4x8ToFloat(shape.color);
    Rasterized rasterized;
    rasterized.position = center + right * fromCenter.x + up * fromCenter.y;
    rasterized.fromCenter = fromCenter;
    rasterized.halfSize = shape.halfSize;
    rasterized.cornerRadii = min(shape.cornerRadii, min(shape.halfSize.x, shape.halfSize.y));
    rasterized.outsetPixels = shape.outsetPixels;
    rasterized.color = toTargetColor(color);
    rasterized.borderColor = toTargetColor(unpackUnorm4x8ToFloat(shape.borderColor));
    rasterized.borderWidth = shape.borderWidth;
    rasterized.widthUnit = shape.widthUnit;
    rasterized.cell = shape.cell;
    rasterized.kind = shape.kind;
    rasterized.distanceRange = shape.distanceRange;
    rasterized.deviation = shape.deviation;
    rasterized.darkness = getDarkness(color.rgb);
    rasterized.shapeIndex = instanceIndex;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    float2 acrossPixelX = ddx(rasterized.fromCenter);
    float2 acrossPixelY = ddy(rasterized.fromCenter);
    float mostUnitsPerPixel = length(float4(acrossPixelX, acrossPixelY));
    if (rasterized.kind == rectangleKind && isAwayFromEdges(rasterized, mostUnitsPerPixel))
    {
        return rasterized.color;
    }

    float2 share = rasterized.fromCenter / (2 * rasterized.halfSize) + 0.5;
    if (rasterized.kind == symbolKind)
    {
        float unitsAcrossPixel = max(mostUnitsPerPixel / sqrt(2.0), smallest);
        float inked = getInkedShare(getSymbolCoverage(rasterized, share, unitsAcrossPixel), rasterized.darkness);
        return float4(rasterized.color.rgb, rasterized.color.a * inked);
    }

    if (rasterized.kind == shadowKind)
    {
        float shaded = getShadowCoverage(rasterized.fromCenter, rasterized.halfSize, rasterized.deviation);
        return float4(rasterized.color.rgb, rasterized.color.a * shaded);
    }

    if (rasterized.kind == imageKind)
    {
        return getImageColor(rasterized.shapeIndex, share);
    }

    Edge edge = getEdge(rasterized.fromCenter, rasterized.halfSize, rasterized.cornerRadii);
    float unitsPerPixel = max(length(float2(dot(edge.outward, acrossPixelX), dot(edge.outward, acrossPixelY))), smallest);
    float distance = edge.distance / unitsPerPixel - rasterized.outsetPixels;
    float thickness = 2 * (min(rasterized.halfSize.x, rasterized.halfSize.y) / unitsPerPixel + rasterized.outsetPixels);
    float coverage = clamp(0.5 - distance, 0, saturate(thickness));

    if (rasterized.kind == colorSquareKind || rasterized.kind == hueStripKind)
    {
        return float4(getGradientColor(rasterized), coverage);
    }

    float borderPixels = rasterized.widthUnit == pixelsUnit ? rasterized.borderWidth : rasterized.borderWidth / unitsPerPixel;
    float border = rasterized.borderWidth > 0 ? saturate(0.5 + distance + borderPixels) : 0;
    float opacity = lerp(rasterized.color.a, rasterized.borderColor.a, border);
    float3 blended = lerp(rasterized.color.rgb * rasterized.color.a, rasterized.borderColor.rgb * rasterized.borderColor.a, border);
    return float4(blended / max(opacity, smallest), opacity * coverage);
}
