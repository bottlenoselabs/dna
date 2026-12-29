#include "Dna.slang"

struct UiQuad
{
    float2 topLeft;
    float2 bottomRight;
    float2 shapeTopLeft;
    float2 shapeBottomRight;
    float4 cornerRadii;
    float4 color;
    float4 borderColor;
    Texture2D<float4>.Handle image;
    float texelsPerPixel;
    float borderWidth;
    uint index;
    uint kind;
};

struct UiArguments
{
    float2 screenSize;
    float2 fontAtlasSize;
    GpuSpan<UiQuad> quads;
    GpuSpan<float4> glyphCells;
    Texture2D<float4>.Handle font;
    Texture2D<float4>.Handle icons;
    SamplerState.Handle sampling;
    float convertsToLinear;
    float fontDistanceRange;
    float iconCellSize;
    uint iconColumnCount;
    uint iconRowCount;
    float iconDistanceRange;
    float shadowDeviation;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 shapePixel;
    nointerpolation float2 shapeSize;
    nointerpolation float4 cornerRadii;
    nointerpolation float4 color;
    nointerpolation float4 borderColor;
    nointerpolation float borderWidth;
    nointerpolation uint index;
    nointerpolation uint kind;
    nointerpolation float darkness;
};

static const uint glyphKind = 0;
static const uint iconKind = 2;
static const uint shadowKind = 3;
static const uint colorSquareKind = 4;
static const uint hueStripKind = 5;
static const uint imageKind = 6;
static const uint verticesPerQuad = 6;
static const float brightestDarkText = 0.5;
static const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(1, 1), float2(0, 0), float2(1, 1), float2(0, 1) };

DNA_ARGUMENTS(UiArguments, ui);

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
    return float4(ui.convertsToLinear != 0 ? linearColor : color.rgb, color.a);
}

float getDarkness(float3 srgb)
{
    float brightness = dot(srgb, float3(0.2126, 0.7152, 0.0722));
    return ui.convertsToLinear != 0 ? saturate(1 - brightness / brightestDarkText) : 0;
}

float getInkedShare(float coverage, float darkness)
{
    float coverageOnLight = 1 - toLinear(1 - coverage).r;
    return lerp(coverage, coverageOnLight, darkness);
}

float distanceToEdge(float2 shapePixel, float2 shapeSize, float4 cornerRadii)
{
    float2 halfSize = shapeSize / 2;
    float2 fromCenter = shapePixel - halfSize;
    float2 topOrBottom = fromCenter.y < 0 ? cornerRadii.xy : cornerRadii.wz;
    float radius = fromCenter.x < 0 ? topOrBottom.x : topOrBottom.y;
    float2 pastCorner = abs(fromCenter) - halfSize + radius;
    float outside = length(max(pastCorner, 0));
    float inside = min(max(pastCorner.x, pastCorner.y), 0);
    return outside + inside - radius;
}

float getMiddle(float3 values)
{
    float smallerOfTwo = min(values.r, values.g);
    float largerOfTwo = max(values.r, values.g);
    return max(smallerOfTwo, min(largerOfTwo, values.b));
}

float getCoverage(float3 distances, float distanceRange, float pixelsPerTexel)
{
    float texelsInside = (getMiddle(distances) - 0.5) * distanceRange;
    return saturate(0.5 + texelsInside * pixelsPerTexel);
}

float getGlyphCoverage(uint glyph, float2 shapePixel, float2 shapeSize)
{
    float4 cell = ui.glyphCells[glyph];
    float2 texel = lerp(cell.xy, cell.zw, shapePixel / shapeSize);
    float3 distances = ui.font.SampleLevel(ui.sampling, texel / ui.fontAtlasSize, 0).rgb;
    float pixelsPerTexel = shapeSize.x / (cell.z - cell.x);
    return getCoverage(distances, ui.fontDistanceRange, pixelsPerTexel);
}

float getIconCoverage(uint icon, float2 shapePixel, float2 shapeSize)
{
    float2 cell = float2(icon % ui.iconColumnCount, icon / ui.iconColumnCount);
    float2 cellCount = float2(ui.iconColumnCount, ui.iconRowCount);
    float2 coordinate = (cell + shapePixel / shapeSize) / cellCount;
    float3 distances = ui.icons.SampleLevel(ui.sampling, coordinate, 0).rgb;
    float pixelsPerTexel = shapeSize.x / ui.iconCellSize;
    return getCoverage(distances, ui.iconDistanceRange, pixelsPerTexel);
}

float2 getBellCurveShareBelow(float2 deviations)
{
    float2 distance = abs(deviations) / sqrt(2.0);
    float2 series = 1 + distance * (0.278393 + distance * (0.230389 + distance * (0.000972 + distance * 0.078108)));
    float2 seriesSquared = series * series;
    float2 shareBeyond = 0.5 / (seriesSquared * seriesSquared);
    return select(deviations < 0, shareBeyond, 1 - shareBeyond);
}

float getShadowCoverage(float2 shapePixel, float2 shapeSize)
{
    float2 shareAfterStart = getBellCurveShareBelow(shapePixel / ui.shadowDeviation);
    float2 shareAfterEnd = getBellCurveShareBelow((shapePixel - shapeSize) / ui.shadowDeviation);
    float2 shareInShape = shareAfterStart - shareAfterEnd;
    return shareInShape.x * shareInShape.y;
}

float3 getHue(float hue)
{
    float3 fromEachPrimary = abs(frac(hue + float3(0, 2.0 / 3, 1.0 / 3)) * 6 - 3);
    return saturate(fromEachPrimary - 1);
}

float4 getColorSquare(float hue, float2 share)
{
    float3 brightest = lerp(1, getHue(hue), share.x);
    return toTargetColor(float4(brightest * (1 - share.y), 1));
}

float4 getImageColor(uint quadIndex, float2 share)
{
    UiQuad quad = ui.quads[quadIndex];
    float level = log2(max(quad.texelsPerPixel, 1));
    float3 linearColor = quad.image.SampleLevel(ui.sampling, share, level).rgb;
    return float4(ui.convertsToLinear != 0 ? linearColor : toSrgb(linearColor), 1);
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    uint quadIndex = vertexIndex / verticesPerQuad;
    UiQuad quad = ui.quads[quadIndex];
    float2 corner = corners[vertexIndex % verticesPerQuad];
    float2 screenPixel = lerp(quad.topLeft, quad.bottomRight, corner);
    float2 clip = screenPixel / ui.screenSize * 2 - 1;
    float2 shapeSize = quad.shapeBottomRight - quad.shapeTopLeft;

    Rasterized rasterized;
    rasterized.position = float4(clip.x, -clip.y, 0, 1);
    rasterized.shapePixel = screenPixel - quad.shapeTopLeft;
    rasterized.shapeSize = shapeSize;
    rasterized.cornerRadii = min(quad.cornerRadii, min(shapeSize.x, shapeSize.y) / 2);
    rasterized.color = toTargetColor(quad.color);
    rasterized.borderColor = toTargetColor(quad.borderColor);
    rasterized.borderWidth = quad.borderWidth;
    rasterized.index = quad.kind == imageKind ? quadIndex : quad.index;
    rasterized.kind = quad.kind;
    rasterized.darkness = getDarkness(quad.color.rgb);
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    if (rasterized.kind == glyphKind)
    {
        float coverage = getGlyphCoverage(rasterized.index, rasterized.shapePixel, rasterized.shapeSize);
        float inked = getInkedShare(coverage, rasterized.darkness);
        return float4(rasterized.color.rgb, rasterized.color.a * inked);
    }

    if (rasterized.kind == iconKind)
    {
        float coverage = getIconCoverage(rasterized.index, rasterized.shapePixel, rasterized.shapeSize);
        float inked = getInkedShare(coverage, rasterized.darkness);
        return float4(rasterized.color.rgb, rasterized.color.a * inked);
    }

    if (rasterized.kind == shadowKind)
    {
        float shaded = getShadowCoverage(rasterized.shapePixel, rasterized.shapeSize);
        return float4(rasterized.color.rgb, rasterized.color.a * shaded);
    }

    if (rasterized.kind == imageKind)
    {
        return getImageColor(rasterized.index, rasterized.shapePixel / rasterized.shapeSize);
    }

    float distance = distanceToEdge(rasterized.shapePixel, rasterized.shapeSize, rasterized.cornerRadii);
    float coverage = saturate(0.5 - distance);
    float2 gradientSize = rasterized.shapeSize - 2 * rasterized.borderWidth;
    float2 share = saturate((rasterized.shapePixel - rasterized.borderWidth) / gradientSize);
    if (rasterized.kind == colorSquareKind)
    {
        return float4(getColorSquare(rasterized.color.a, share).rgb, coverage);
    }

    if (rasterized.kind == hueStripKind)
    {
        return float4(toTargetColor(float4(getHue(share.x), 1)).rgb, coverage);
    }

    float border = rasterized.borderWidth > 0 ? saturate(0.5 + distance + rasterized.borderWidth) : 0;
    float4 color = lerp(rasterized.color, rasterized.borderColor, border);
    return float4(color.rgb, color.a * coverage);
}
