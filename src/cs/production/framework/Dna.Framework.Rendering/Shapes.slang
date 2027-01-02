#include "Dna.slang"

struct Shape
{
    float2 center;
    float2 halfSize;
    float2 clipMinimum;
    float2 clipMaximum;
    float4 cornerRadii;
    float4 kindValues;
    Texture2D<float4>.Handle image;
    float2 right;
    float borderWidth;
    float outsetPixels;
    float edgePixels;
    int planeIndex;
    int variant;
    uint kind;
    float distanceRange;
    float deviation;
    uint color;
    uint borderColor;
    float hue;
    float halfThickness;
};

struct ShapeDash
{
    float4 unused1;
    float4 unused2;
    float4 unused3;
    float4 unused4;
    float period;
    uint steps;
    float2 unused5;
    float4 unused6;
    float4 unused7;
    float4 unused8;
};

struct ShapePlaneAxes
{
    float4 right;
    float4 up;
    float4 origin;
};

struct ShapeClip
{
    float4 toRight;
    float4 toUp;
    float4 toDepth;
    float4 cornerRadii;
    float2 halfSize;
    uint outerIndex;
    float edgePixels;
    float2 drawnMinimum;
    float2 drawnMaximum;
    float2 positionInTexture;
    uint isDrawn;
    uint isInverted;
};

struct ShapeGradient
{
    float4 startColor;
    float4 endColor;
    float2 start;
    float2 towardEnd;
    uint kind;
    uint repeat;
    uint isOnShape;
    uint firstStop;
    uint stopCount;
    uint unused1;
    uint unused2;
    uint unused3;
};

struct ShapeGradientStop
{
    float4 color;
    float position;
    float colorShare;
    uint unused1;
    uint unused2;
};

struct ShapeAxes
{
    float4 center;
    float4 right;
    float4 up;
};

struct ShapeArguments
{
    GpuSpan<Shape> shapes;
    GpuSpan<ShapeDash> dashes;
    GpuSpan<ShapePlaneAxes> planes;
    GpuSpan<ShapeClip> clips;
    GpuSpan<ShapeGradient> gradients;
    GpuSpan<ShapeGradientStop> gradientStops;
    float4 worldToClipRow1;
    float4 worldToClipRow2;
    float4 worldToClipRow3;
    float4 worldToClipRow4;
    float4 layerToImage;
    SamplerState.Handle sampling;
    Texture2D<float4>.Handle clipTexture;
    float2 imageSize;
    float convertsToLinear;
    uint firstShape;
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
    nointerpolation float edgePixels;
    nointerpolation float4 kindValues;
    nointerpolation uint kind;
    nointerpolation float distanceRange;
    nointerpolation float deviation;
    nointerpolation float darkness;
    nointerpolation uint shapeIndex;
    nointerpolation uint2 gradientIndices;
};

struct RasterizedLayer
{
    float4 position : SV_Position;
    float2 pixel;
    nointerpolation uint shapeIndex;
};

struct BlurredOutline
{
    float2 halfSize;
    float2 radii;
    float ellipseInset;
    float4 cornerSizes;
    float2 cornerInset;
    uint kind;
};

struct Edge
{
    float distance;
    float2 outward;
};

struct PathSegment
{
    float2 previous;
    float2 start;
    float2 end;
    float2 next;
    int toPrevious;
    int toNext;
    float lengthBefore;
    float lengthAfter;
    float miterLimit;
    float previousHalfWidth;
    float startHalfWidth;
    float endHalfWidth;
    float nextHalfWidth;
    float firstHalfWidth;
    float lastHalfWidth;
    uint startJoin;
    uint endJoin;
    uint startCap;
    uint endCap;
    bool previousStartsStraight;
    bool nextEndsStraight;
    bool isTapered;
    float edgePixels;
};

struct PathTurn
{
    float2 outward;
    float size;
    float halfCos;
    bool isOutside;
};

struct PathSpace
{
    float2 right;
    float2 up;
};

struct PathTaper
{
    float2 direction;
    float2 across;
    float length;
    float sine;
    float cosine;
    float startReach;
    float endReach;
    bool isTapered;
    bool isStartCovered;
    bool isEndCovered;
};

struct PathJoint
{
    PathTaper before;
    PathTaper after;
    PathSpace space;
    float fade;
    float reach;
    bool isCut;
};

struct PathCorner
{
    Edge cut;
    float outerSide;
    bool isPastHalfTurn;
};

struct PathPixel
{
    float2 position;
    float3 inImage;
    float2 acrossPixelX;
    float2 acrossPixelY;
};

struct GradientShare
{
    float share;
    float sharePerPixel;
};

struct GradientWindow
{
    float2 inside;
    float2 beforeStart;
    float2 pastEnd;
    float startColorWidth;
    float endColorWidth;
    bool isInside;
};

struct GradientPosition
{
    float2 fromStart;
    float2 acrossPixelX;
    float2 acrossPixelY;
};

struct PathDash
{
    float period;
    float length;
    float offset;
    float pathLength;
    float tolerance;
    bool isFlat;
    bool hasEnds;
};

struct DashPlace
{
    float along;
    float start;
    float end;
    float nextStart;
    bool isInDash;
    bool hasStart;
    bool hasEnd;
    bool hasNext;
};

struct OutlineCorner
{
    float2 position;
    float radius;
};

struct OutlineSide
{
    float2 start;
    float2 direction;
    float2 alongStartCorner;
    float2 alongEndCorner;
    float2 straight;
    float2 radii;
    float2 tangentsOfHalfTurns;
    float2 halfTurns;
    float sideLength;
    float length;
};

struct OutlinePlace
{
    float along;
    float scale;
    float distance;
    float2 pastSide;
    float2 pastNotch;
    float2 direction;
};

struct Outline
{
    OutlinePlace nearest;
    OutlinePlace other;
    float pixelsPastNearest;
    float length;
};

struct PathPart
{
    float2 start;
    float2 end;
    float startHalfWidth;
    float endHalfWidth;
    float lengthBefore;
};

struct PathCut
{
    float2 toCut;
    float2 direction;
    float halfWidth;
};

struct PathView
{
    ShapeAxes axes;
    PathPixel pixel;
    PathSpace space;
    bool isOnImage;
};

struct DashedEdge
{
    Edge edge;
    float2 direction;
    float lengthScale;
};

struct PathCoverage
{
    float distance;
    float unitsPerPixel;
    float halfWidth;
    float solidDistance;
    float borderDistance;
    float borderUnitsPerPixel;
    float dashPixels;
    float gapPixels;
    float periodPixels;
    bool isDrawnByThis;
};

static const uint rectangleKind = 0;
static const uint symbolKind = 1;
static const uint shadowKind = 2;
static const uint imageKind = 3;
static const uint colorSquareKind = 4;
static const uint hueStripKind = 5;
static const uint ellipseKind = 6;
static const uint rectangleChamferedKind = 7;
static const uint starKind = 8;
static const uint triangleKind = 9;
static const uint roundArcKind = 10;
static const uint flatArcKind = 11;
static const uint roundJoin = 1;
static const uint miterJoin = 2;
static const uint roundCap = 0;
static const uint flatCap = 1;
static const uint endJoinShift = 2;
static const uint startCapShift = 4;
static const uint endCapShift = 6;
static const uint styleMask = 3;
static const uint previousStartsStraight = 1 << 8;
static const uint nextEndsStraight = 1 << 9;
static const uint hasFlatDashes = 1 << 10;
static const uint hasDashesWithEnds = 1 << 11;
static const int hasDashesOnBorder = 1 << 13;
static const int isBlurred = 1 << 14;
static const int isWidthOnPlane = 1 << 15;
static const float stepsPerPeriod = 1 << 16;
static const uint mostSegmentsToCut = 32;
static const uint linearGradient = 0;
static const uint radialGradient = 1;
static const uint conicalGradient = 2;
static const uint squareGradient = 3;
static const uint crossGradient = 4;
static const uint spiralClockwiseGradient = 5;
static const uint spiralCounterclockwiseGradient = 6;
static const uint restartedGradient = 1;
static const uint mirroredGradient = 2;
static const uint smoothlyMirroredGradient = 3;
static const int sliceMask = 0xFF;
static const int hasGradient = 1 << 16;
static const int hasBorderGradient = 1 << 17;
static const uint clipIndexShift = 18;
static const int isAddedLayer = 1;
static const uint pixelsUnit = 0;
static const uint planeUnit = 1;
static const float brightestDarkText = 0.5;
static const float deviationsInShadow = 3;
static const float deviationsInBlur = 3.5;
static const float pixelDeviation = 0.28867513;
static const float fadePixels = 1;
static const float smallestEdgePixels = 1e-3;
static const float smallest = 1e-20;
static const float farAway = 1e20;
static const float smallestDepth = 1e-5;
static const float smallestShare = 1e-6;
static const float colorStep = 1.0 / 255;
static const float smallestSlant = 0.01;
static const float pi = 3.14159265358979323846;
static const float slicesPerRing = 16;
static const float ringFadePixels = 2;
static const uint ellipseSteps = 4;
static const uint insetEllipseSteps = 4;
static const float4 quadraturePositions = float4(0.18343464, 0.52553241, 0.79666648, 0.96028986);
static const float4 quadratureWeights = float4(0.36268378, 0.31370665, 0.22238103, 0.10122854);
static const float smallestCutShare = 1e-3;
static const int mostPathNeighbors = 8;
static const float mostStretchAtCut = 0.05;
static const float smallestDepthShare = 0.01;
static const float smallestTaperCosine = 0.5;
static const float mostSineAtCut = 0.8;
static const float pathOverlapMargin = 2;
static const float pathPixelSteps = 16;
static const float pathJointOverlap = 1e-3;
static const float smallestTurn = 1e-4;
static const float2 rectangleCorners[4] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, 1) };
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

float getEdgePixels(float edgePixels)
{
    return edgePixels > 0 ? max(edgePixels, smallestEdgePixels) : 1;
}

uint getWidthUnit(Shape shape)
{
    return (shape.variant & isWidthOnPlane) != 0 ? planeUnit : pixelsUnit;
}

ShapeAxes getShapeAxes(Shape shape)
{
    ShapePlaneAxes plane = drawing.planes[shape.planeIndex];
    float4 planeRight = toClip(plane.right);
    float4 planeUp = toClip(plane.up);
    ShapeAxes axes;
    axes.center = toClip(plane.origin) + planeRight * shape.center.x + planeUp * shape.center.y;
    axes.right = planeRight * shape.right.x + planeUp * shape.right.y;
    axes.up = planeUp * shape.right.x - planeRight * shape.right.y;
    return axes;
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

    float borderUnits = getWidthUnit(shape) == pixelsUnit ? shape.borderWidth * unitsPerPixel : shape.borderWidth;
    return max(radius - borderUnits - unitsPerPixel * ringFadePixels * getEdgePixels(shape.edgePixels), 0);
}

float2 getRingCorner(Shape shape, float2 corner, float4 center, float4 right, float4 up)
{
    float2 outward = getDirection((shape.variant & sliceMask) - 0.5 + corner.x / 2);
    if (corner.y < 0)
    {
        return outward * getInnerRadius(shape, center, right, up);
    }

    float radius = shape.halfSize.x;
    float unitsPerPixel = getUnitsPerPixelAcrossRing(outward, radius, center, right, up, smallestSlant);
    return outward * (radius + unitsPerPixel * ringFadePixels * getEdgePixels(shape.edgePixels)) / cos(pi / slicesPerRing);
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

Edge getSideEdge(float2 position, float2 start, float2 end)
{
    float2 startToEnd = end - start;
    float2 startToPosition = position - start;
    float lengthSquared = max(dot(startToEnd, startToEnd), smallest);
    float share = dot(startToPosition, startToEnd) / lengthSquared;
    float2 outward = float2(startToEnd.y, -startToEnd.x) / sqrt(lengthSquared);
    float distanceToLine = dot(startToPosition, outward);
    float2 nearestToPosition = startToPosition - startToEnd * saturate(share);
    float distanceToEnd = length(nearestToPosition);
    bool isNearestToEnd = (share <= 0 || share >= 1) && distanceToEnd > 0;

    Edge edge;
    edge.distance = isNearestToEnd ? distanceToEnd * (distanceToLine > 0 ? 1 : -1) : distanceToLine;
    edge.outward = isNearestToEnd ? nearestToPosition / distanceToEnd : outward;
    return edge;
}

Edge getNearerEdge(Edge first, Edge second)
{
    Edge nearer = second;
    if (abs(first.distance) < abs(second.distance))
    {
        nearer = first;
    }

    bool isOutside = max(first.distance, second.distance) > 0;
    nearer.distance = abs(nearer.distance) * (isOutside ? 1 : -1);
    return nearer;
}

Edge getEllipseEdge(float2 fromCenter, float2 radii)
{
    float largestRadius = max(radii.x, radii.y);
    float2 unitRadii = radii / largestRadius;
    float2 position = abs(fromCenter) / largestRadius;
    float radiiDifference = unitRadii.x * unitRadii.x - unitRadii.y * unitRadii.y;
    float2 direction = sqrt(0.5);
    for (uint step = 0; step < ellipseSteps; step++)
    {
        float2 curveCenter = float2(radiiDifference, -radiiDifference) * direction * direction * direction / unitRadii;
        float curveRadius = length(unitRadii * direction - curveCenter);
        float2 curveCenterToPosition = position - curveCenter;
        float2 towardPosition = curveCenterToPosition / max(length(curveCenterToPosition), smallest);
        float2 nextDirection = saturate((curveCenter + towardPosition * curveRadius) / unitRadii);
        float nextLength = length(nextDirection);
        direction = nextLength > 0 ? nextDirection / nextLength : direction;
    }

    float distance = length(position - unitRadii * direction) * largestRadius;
    bool isOutside = length(position / unitRadii) > 1;

    Edge edge;
    edge.distance = isOutside ? distance : -distance;
    edge.outward = normalize(direction / unitRadii) * select(fromCenter < 0, -1, 1);
    return edge;
}

Edge getRectangleChamferedEdge(float2 fromCenter, float2 halfSize, float4 cornerCuts)
{
    Edge edge;
    edge.distance = -farAway;
    edge.outward = float2(1, 0);
    for (uint index = 0; index < 4; index++)
    {
        uint next = (index + 1) % 4;
        uint previous = (index + 3) % 4;
        float2 fromPrevious = (rectangleCorners[index] - rectangleCorners[previous]) / 2;
        float2 toNext = (rectangleCorners[next] - rectangleCorners[index]) / 2;
        float2 corner = rectangleCorners[index] * halfSize;
        float2 cutEnd = corner + toNext * cornerCuts[index];
        float2 nextCutStart = rectangleCorners[next] * halfSize - toNext * cornerCuts[next];
        edge = getNearerEdge(edge, getSideEdge(fromCenter, corner - fromPrevious * cornerCuts[index], cutEnd));
        edge = getNearerEdge(edge, getSideEdge(fromCenter, cutEnd, nextCutStart));
    }

    return edge;
}

Edge getStarEdge(float2 fromCenter, float2 point, float2 notch, float pointToNotchAngle)
{
    float pointToPointAngle = 2 * pointToNotchAngle;
    float angle = any(fromCenter != 0) ? atan2(fromCenter.y, fromCenter.x) : 0;
    float nearestPointAngle = round(angle / pointToPointAngle) * pointToPointAngle;
    float2 towardPoint = float2(cos(nearestPointAngle), sin(nearestPointAngle));
    float2 besidePoint = float2(-towardPoint.y, towardPoint.x);
    float2 position = float2(dot(fromCenter, towardPoint), dot(fromCenter, besidePoint));
    float side = position.y < 0 ? -1 : 1;

    Edge edge = getSideEdge(float2(position.x, abs(position.y)), point, notch);
    edge.outward = towardPoint * edge.outward.x + besidePoint * edge.outward.y * side;
    return edge;
}

Edge getTriangleEdge(float2 fromCenter, float2 first, float2 second)
{
    float2 third = -(first + second);
    Edge firstEdge = getSideEdge(fromCenter, first, second);
    Edge secondEdge = getSideEdge(fromCenter, second, third);
    Edge thirdEdge = getSideEdge(fromCenter, third, first);
    return getNearerEdge(getNearerEdge(firstEdge, secondEdge), thirdEdge);
}

Edge getRoundArcEdge(float2 fromCenter, float radius, float halfWidth, float2 towardEnd)
{
    float side = fromCenter.y < 0 ? -1 : 1;
    float2 position = float2(fromCenter.x, abs(fromCenter.y));
    bool isPastEnd = position.y * towardEnd.x > position.x * towardEnd.y;
    float centerToPosition = length(position);
    float2 outward = centerToPosition > 0 ? position / centerToPosition : float2(1, 0);
    float2 nearest = isPastEnd ? towardEnd * radius : outward * radius;
    float2 nearestToPosition = position - nearest;
    float distance = length(nearestToPosition);

    Edge edge;
    edge.distance = distance - halfWidth;
    edge.outward = (distance > 0 ? nearestToPosition / distance : outward) * float2(1, side);
    return edge;
}

Edge getFlatArcEdge(float2 fromCenter, float radius, float halfWidth, float2 towardEnd)
{
    float side = fromCenter.y < 0 ? -1 : 1;
    float2 position = float2(fromCenter.x, abs(fromCenter.y));
    bool isPastEnd = position.y * towardEnd.x > position.x * towardEnd.y;
    float centerToPosition = length(position);
    float innerRadius = max(radius - halfWidth, 0);
    float outerRadius = radius + halfWidth;

    Edge edge = getSideEdge(position, towardEnd * outerRadius, towardEnd * innerRadius);
    if (!isPastEnd)
    {
        Edge rim;
        rim.distance = max(centerToPosition - outerRadius, innerRadius - centerToPosition);
        rim.outward = centerToPosition > 0 ? position / centerToPosition : float2(1, 0);
        edge = getNearerEdge(rim, edge);
    }

    edge.outward.y *= side;
    return edge;
}

PathSegment getPathSegment(Shape shape, bool isTapered)
{
    PathSegment segment;
    segment.previous = shape.cornerRadii.xy;
    segment.start = shape.kindValues.xy;
    segment.end = shape.kindValues.zw;
    segment.next = shape.cornerRadii.zw;
    segment.toPrevious = int(shape.halfSize.x);
    segment.toNext = int(shape.halfSize.y);
    segment.lengthBefore = shape.distanceRange;
    segment.lengthAfter = shape.deviation;
    segment.miterLimit = shape.hue;
    segment.previousHalfWidth = isTapered ? shape.clipMinimum.x : shape.outsetPixels;
    segment.startHalfWidth = isTapered ? shape.clipMinimum.y : shape.outsetPixels;
    segment.endHalfWidth = isTapered ? shape.clipMaximum.x : shape.outsetPixels;
    segment.nextHalfWidth = isTapered ? shape.clipMaximum.y : shape.outsetPixels;
    segment.firstHalfWidth = shape.outsetPixels;
    segment.lastHalfWidth = shape.halfThickness;
    uint variant = uint(shape.variant);
    segment.startJoin = variant & styleMask;
    segment.endJoin = (variant >> endJoinShift) & styleMask;
    segment.startCap = (variant >> startCapShift) & styleMask;
    segment.endCap = (variant >> endCapShift) & styleMask;
    segment.previousStartsStraight = isTapered && (variant & previousStartsStraight) != 0;
    segment.nextEndsStraight = isTapered && (variant & nextEndsStraight) != 0;
    segment.isTapered = isTapered;
    segment.edgePixels = getEdgePixels(shape.edgePixels);
    return segment;
}

float2 toSpace(PathSpace space, float2 displacement)
{
    return space.right * displacement.x + space.up * displacement.y;
}

PathSpace getPlaneSpace()
{
    PathSpace space;
    space.right = float2(1, 0);
    space.up = float2(0, 1);
    return space;
}

PathSpace getPathSpace(float4 position, ShapeAxes axes, bool isInPixels)
{
    PathSpace space = getPlaneSpace();
    if (isInPixels)
    {
        space.right = getPixelsPerUnit(position, axes.right);
        space.up = getPixelsPerUnit(position, axes.up);
    }

    return space;
}

float4 getPositionOnPlane(ShapeAxes axes, float2 fromCenter)
{
    return axes.center + axes.right * fromCenter.x + axes.up * fromCenter.y;
}

float2 getLongerWhereDeeper(ShapeAxes axes, float2 start, float2 displacement)
{
    float depth = getPositionOnPlane(axes, start).w;
    float deeper = axes.right.w * displacement.x + axes.up.w * displacement.y;
    return displacement / (depth > 0 ? clamp(1 - deeper / depth, smallestDepthShare, 1) : 1);
}

float getOrientation(PathSpace space)
{
    return space.right.x * space.up.y - space.right.y * space.up.x < 0 ? -1 : 1;
}

float2 toPlane(PathSpace space, float2 pixels)
{
    float area = space.right.x * space.up.y - space.right.y * space.up.x;
    float smallestArea = max(length(space.right) * length(space.up) * smallestSlant, smallest);
    float2 displacement = float2(pixels.x * space.up.y - pixels.y * space.up.x, pixels.y * space.right.x - pixels.x * space.right.y);
    return displacement * getOrientation(space) / max(abs(area), smallestArea);
}

PathTaper createTaper(bool isTapered, float2 startToEnd, float startHalfWidth, float endHalfWidth, bool startsStraight, bool endsStraight)
{
    PathTaper taper;
    taper.length = length(startToEnd);
    taper.direction = startToEnd / taper.length;
    taper.across = float2(-taper.direction.y, taper.direction.x);
    taper.sine = 0;
    taper.cosine = 1;
    taper.startReach = startHalfWidth;
    taper.endReach = endHalfWidth;
    taper.isTapered = isTapered;
    taper.isStartCovered = false;
    taper.isEndCovered = false;
    if (isTapered && startHalfWidth != endHalfWidth)
    {
        float straightNarrowing = (startsStraight ? startHalfWidth : 0) - (endsStraight ? endHalfWidth : 0);
        float roundNarrowing = startHalfWidth - endHalfWidth - straightNarrowing;
        float side = length(float2(taper.length, straightNarrowing));
        float2 towardSide = float2(taper.length, straightNarrowing) / side;
        float roundSine = clamp(roundNarrowing / side, -1, 1);
        float roundCosine = sqrt(1 - roundSine * roundSine);
        taper.sine = roundSine * towardSide.x + roundCosine * towardSide.y;
        taper.cosine = roundCosine * towardSide.x - roundSine * towardSide.y;
        taper.startReach *= startsStraight ? taper.cosine : 1;
        taper.endReach *= endsStraight ? taper.cosine : 1;
        taper.isStartCovered = roundNarrowing <= -side;
        taper.isEndCovered = roundNarrowing >= side;
    }

    return taper;
}

PathTaper getTaper(PathSegment segment, PathSpace space)
{
    bool startsStraight = segment.toPrevious == 0 && segment.startCap != roundCap;
    bool endsStraight = segment.toNext == 0 && segment.endCap != roundCap;
    return createTaper(segment.isTapered, toSpace(space, segment.end - segment.start), segment.startHalfWidth, segment.endHalfWidth, startsStraight, endsStraight);
}

PathTaper getPreviousTaper(PathSegment segment, PathSpace space)
{
    return createTaper(segment.isTapered, toSpace(space, segment.start - segment.previous), segment.previousHalfWidth, segment.startHalfWidth, segment.previousStartsStraight, false);
}

PathTaper getNextTaper(PathSegment segment, PathSpace space)
{
    return createTaper(segment.isTapered, toSpace(space, segment.next - segment.end), segment.endHalfWidth, segment.nextHalfWidth, false, segment.nextEndsStraight);
}

float getLengthScale(PathTaper taper, float2 start, float2 end)
{
    return taper.length / distance(start, end);
}

float2 getOutward(PathTaper taper, float side)
{
    float2 sideways = taper.across * side;
    return taper.isTapered ? taper.direction * taper.sine + sideways * taper.cosine : sideways;
}

float2 getAlong(PathTaper taper, float side)
{
    return taper.isTapered ? taper.direction * taper.cosine - taper.across * side * taper.sine : taper.direction;
}

float getSide(PathTaper taper, float2 point)
{
    return dot(point, taper.across) > 0 ? -1 : 1;
}

bool isCovered(PathTaper taper)
{
    return taper.isStartCovered || taper.isEndCovered;
}

float getBeforeStart(PathTaper taper, float2 start, float side)
{
    if (isCovered(taper))
    {
        return taper.isEndCovered ? 1 : -1;
    }

    return dot(start, getAlong(taper, side));
}

float getAfterEnd(PathTaper taper, float2 end, float side)
{
    if (isCovered(taper))
    {
        return taper.isStartCovered ? 1 : -1;
    }

    return -dot(end, getAlong(taper, side));
}

PathTurn getPathTurn(PathTaper before, PathTaper after, float side)
{
    float2 alongBefore = getAlong(before, side);
    float2 alongAfter = getAlong(after, side);
    float2 difference = alongBefore - alongAfter;
    bool isSideOfTurn = dot(before.across, after.direction) > 0 ? side < 0 : side > 0;
    bool isWider = after.sine >= before.sine;
    bool isTurningAway = dot(getOutward(before, side), alongAfter) < 0;
    PathTurn turn;
    turn.size = length(difference);
    turn.outward = difference / max(turn.size, smallest);
    turn.isOutside = isSideOfTurn == isWider ? isSideOfTurn : isTurningAway;
    turn.halfCos = length(alongBefore + alongAfter) / 2 * (dot(turn.outward, getOutward(before, side)) < 0 ? -1 : 1);
    return turn;
}

uint getPathJoin(uint join, PathTaper before, PathTaper after)
{
    return isCovered(before) || isCovered(after) ? roundJoin : join;
}

bool isOverlapping(PathTaper first, PathTaper second, float lengthBetween, float halfWidth)
{
    if (isCovered(first) || isCovered(second))
    {
        return true;
    }

    for (int side = -1; side <= 1; side += 2)
    {
        float halfTurnSin = length(getAlong(first, side) - getAlong(second, side));
        float halfTurnCos = length(getAlong(first, side) + getAlong(second, side));
        if (halfWidth * halfTurnSin * pathOverlapMargin > halfTurnCos * lengthBetween / 2)
        {
            return true;
        }

        if (!first.isTapered)
        {
            return false;
        }
    }

    return false;
}

bool isStretched(PathSpace space)
{
    float rightSquared = dot(space.right, space.right);
    float upSquared = dot(space.up, space.up);
    float difference = max(abs(rightSquared - upSquared), abs(dot(space.right, space.up)));
    return difference > mostStretchAtCut * rightSquared;
}

float2 getCutCorner(PathJoint joint, float side)
{
    float2 bisector = getOutward(joint.before, side) + getOutward(joint.after, side);
    return bisector * 2 * joint.reach / max(dot(bisector, bisector), smallest);
}

PathJoint getPathJoint(PathSegment segment, bool isAtEnd, ShapeAxes axes, bool isInPixels)
{
    float4 position = getPositionOnPlane(axes, isAtEnd ? segment.end : segment.start);
    PathSpace pixelSpace = getPathSpace(position, axes, true);
    PathJoint joint;
    joint.fade = fadePixels * segment.edgePixels / (isInPixels ? 1 : max(length(pixelSpace.right), smallest));
    joint.space = getPathSpace(position, axes, isInPixels);
    joint.reach = (isAtEnd ? segment.endHalfWidth : segment.startHalfWidth) + joint.fade * (1 + mostStretchAtCut);
    PathTaper taper = getTaper(segment, joint.space);
    joint.before = taper;
    joint.after = taper;
    if (isAtEnd)
    {
        joint.after = getNextTaper(segment, joint.space);
    }
    else
    {
        joint.before = getPreviousTaper(segment, joint.space);
    }

    float shortest = min(joint.before.length, joint.after.length);
    float mostSine = max(abs(joint.before.sine), abs(joint.after.sine));
    bool isGentle = !segment.isTapered || (mostSine < mostSineAtCut && mostSine * joint.reach < shortest / 2);
    bool hasNeighbor = (isAtEnd ? segment.toNext : segment.toPrevious) != 0;
    bool hasPerspective = axes.right.w != 0 || axes.up.w != 0;
    bool isEvenlyScaled = isInPixels ? !hasPerspective : !isStretched(pixelSpace);
    joint.isCut = hasNeighbor && isEvenlyScaled && isGentle && !isOverlapping(joint.before, joint.after, shortest, joint.reach);
    return joint;
}

int2 getPathNeighbors(uint shapeIndex, PathSegment segment, PathJoint joint, bool isAhead)
{
    PathTaper taper = getTaper(segment, joint.space);
    float widest = max(segment.startHalfWidth, segment.endHalfWidth) + joint.fade / 2;
    float lengthBetween = 0;
    int offset = 0;
    int2 farthest = 0;
    int toNeighbor = isAhead ? segment.toNext : segment.toPrevious;
    for (int step = 1; step <= mostPathNeighbors && toNeighbor != 0 && (segment.isTapered || lengthBetween < (pi + 1) * widest); step++)
    {
        offset += toNeighbor;
        PathSegment neighbor = getPathSegment(drawing.shapes[int(shapeIndex) + offset], segment.isTapered);
        widest = max(widest, max(neighbor.startHalfWidth, neighbor.endHalfWidth) + joint.fade / 2);
        bool isInReach = lengthBetween < (pi + 1) * widest;
        if (step == 1 ? !joint.isCut : isInReach && isOverlapping(taper, getTaper(neighbor, joint.space), lengthBetween, widest))
        {
            farthest = int2(offset, step);
        }

        lengthBetween += length(toSpace(joint.space, neighbor.end - neighbor.start));
        toNeighbor = isAhead ? neighbor.toNext : neighbor.toPrevious;
    }

    return farthest;
}

bool isPathMiter(PathSegment segment, uint join, float halfTurnCos)
{
    return join == miterJoin && halfTurnCos * segment.miterLimit >= 1;
}

float getPastStart(PathSegment segment, PathTaper taper)
{
    float pastCap = segment.toPrevious == 0 && segment.startCap != flatCap ? segment.startHalfWidth : 0;
    if (!segment.isTapered)
    {
        return pastCap;
    }

    return max(max(pastCap, -taper.sine * segment.startHalfWidth), segment.endHalfWidth - taper.length);
}

float getPastEnd(PathSegment segment, PathTaper taper, PathTaper next, float fade)
{
    float pastCircle = segment.isTapered ? segment.startHalfWidth - taper.length : 0;
    if (segment.toNext == 0)
    {
        return max(segment.endCap == flatCap ? 0 : segment.endHalfWidth, pastCircle);
    }

    if (!segment.isTapered && dot(taper.direction, next.direction) > 0)
    {
        return abs(dot(taper.across, next.direction)) * segment.endHalfWidth;
    }

    float past = 1;
    for (int side = -1; side <= 1; side += 2)
    {
        PathTurn turn = getPathTurn(taper, next, side);
        past = turn.isOutside && isPathMiter(segment, segment.endJoin, turn.halfCos) ? max(past, 1 / turn.halfCos) : past;
    }

    return max(past * segment.endHalfWidth + (past - 1) * fade / 2, pastCircle);
}

float2 getQuadCorner(PathSegment segment, PathJoint joint, bool isInPixels, float2 corner, ShapeAxes axes)
{
    bool isAtEnd = corner.x > 0;
    float2 center = isAtEnd ? segment.end : segment.start;
    float side = isInPixels ? corner.y * getOrientation(joint.space) : corner.y;
    if (joint.isCut)
    {
        float2 toCorner = getCutCorner(joint, side);
        return center + (isInPixels ? toPlane(joint.space, toCorner) : toCorner);
    }

    PathTaper taper = getTaper(segment, joint.space);
    float2 fade = fadePixels * segment.edgePixels;
    if (!isInPixels)
    {
        float4 along = axes.right * taper.direction.x + axes.up * taper.direction.y;
        float4 across = axes.right * taper.across.x + axes.up * taper.across.y;
        fade = getUnitsPerPixel(getPositionOnPlane(axes, center), along, across, smallestSlant) * fadePixels * segment.edgePixels;
    }

    float past = fade.x + (isAtEnd ? getPastEnd(segment, taper, joint.after, fade.x) : getPastStart(segment, taper));
    bool hasPerspective = axes.right.w != 0 || axes.up.w != 0;
    bool isStraight = !isInPixels || !hasPerspective;
    float beside = 0;
    if (!segment.isTapered)
    {
        beside = segment.startHalfWidth + fade.y;
    }
    else if (isStraight && taper.cosine > smallestTaperCosine)
    {
        float halfWidth = isAtEnd ? segment.endHalfWidth : segment.startHalfWidth;
        float reach = isAtEnd ? taper.endReach - past * taper.sine : taper.startReach + past * taper.sine;
        beside = max(halfWidth, (reach + fade.x * abs(taper.sine)) / taper.cosine) + fade.y / taper.cosine;
    }
    else
    {
        past = max(past, max(segment.startHalfWidth, segment.endHalfWidth) + fade.x);
        beside = past + fade.y;
    }

    float2 toCorner = taper.direction * corner.x * past + taper.across * side * beside;
    if (isInPixels)
    {
        toCorner = toPlane(joint.space, toCorner);
        toCorner = getLongerWhereDeeper(axes, center, toCorner);
    }

    return center + toCorner;
}

PathPixel getPathPixel(ShapeAxes axes, float2 fromCenter)
{
    float3 center = axes.center.xyw;
    float3 right = axes.right.xyw;
    float3 up = axes.up.xyw;
    float3 clip = center + right * fromCenter.x + up * fromCenter.y;
    float2 stepsPerImage = drawing.imageSize / 2 * pathPixelSteps;
    float3 inImage = float3(round(clip.xy / clip.z * stepsPerImage) / stepsPerImage, 1);
    float3 toX = cross(up, center);
    float3 toY = cross(center, right);
    float3 toScale = cross(right, up);
    float scale = dot(toScale, inImage);

    PathPixel pixel;
    pixel.inImage = inImage;
    pixel.position = float2(dot(toX, inImage), dot(toY, inImage)) / scale;
    pixel.acrossPixelX = (float2(toX.x, toY.x) - pixel.position * toScale.x) / scale * 2 / drawing.imageSize.x;
    pixel.acrossPixelY = (float2(toX.y, toY.y) - pixel.position * toScale.y) / scale * 2 / drawing.imageSize.y;
    return pixel;
}

PathSpace createPixelSpace(float2 acrossX, float2 acrossY)
{
    float area = acrossX.x * acrossY.y - acrossX.y * acrossY.x;
    float unitsPerArea = (area < 0 ? -1 : 1) / max(abs(area), smallest);
    PathSpace space;
    space.right = float2(acrossY.y, -acrossX.y) * unitsPerArea;
    space.up = float2(-acrossY.x, acrossX.x) * unitsPerArea;
    return space;
}

float3 toImage(ShapeAxes axes, PathPixel pixel, float2 position)
{
    float4 clip = getPositionOnPlane(axes, position);
    return float3((clip.xy / clip.w - pixel.inImage.xy) * drawing.imageSize / 2, clip.w);
}

bool tryPutOnImage(inout PathSegment segment, ShapeAxes axes, PathPixel pixel)
{
    float3 previous = toImage(axes, pixel, segment.previous);
    float3 start = toImage(axes, pixel, segment.start);
    float3 end = toImage(axes, pixel, segment.end);
    float3 next = toImage(axes, pixel, segment.next);
    float nearest = min(min(previous.z, start.z), min(end.z, next.z));
    if (nearest <= getPositionOnPlane(axes, pixel.position).w * smallestDepthShare)
    {
        return false;
    }

    segment.lengthBefore *= distance(previous.xy, start.xy) / max(distance(segment.previous, segment.start), smallest);
    segment.lengthAfter *= distance(end.xy, next.xy) / max(distance(segment.end, segment.next), smallest);
    segment.previous = previous.xy;
    segment.start = start.xy;
    segment.end = end.xy;
    segment.next = next.xy;
    return true;
}

Edge createEdge(float distance, float2 outward)
{
    Edge edge;
    edge.distance = distance;
    edge.outward = outward;
    return edge;
}

Edge getOuterEdge(Edge first, Edge second)
{
    if (first.distance > second.distance)
    {
        return first;
    }

    return second;
}

Edge getTaperEdge(PathTaper taper, float2 start, float side)
{
    float2 outward = getOutward(taper, side);
    return createEdge(-dot(start, outward) - taper.startReach, outward);
}

Edge getJointEdge(PathTaper taper, float2 joint, float halfWidth, float side)
{
    float2 outward = getOutward(taper, side);
    return createEdge(-dot(joint, outward) - halfWidth, outward);
}

Edge getRoundEndEdge(float2 point, float2 outward, float halfWidth)
{
    float distance = length(point);
    return createEdge(distance - halfWidth, distance > 0 ? -point / distance : outward);
}

PathCorner getPathCorner(PathSegment segment, uint join, float2 joint, float halfWidth, PathTaper before, PathTaper after)
{
    PathCorner corner;
    corner.cut = createEdge(-farAway, before.direction);
    corner.outerSide = 0;
    corner.isPastHalfTurn = false;
    for (int side = -1; side <= 1; side += 2)
    {
        PathTurn turn = getPathTurn(before, after, side);
        corner.outerSide += turn.isOutside ? side : 0;
        if (turn.isOutside && turn.size > smallestTurn && !isPathMiter(segment, join, turn.halfCos))
        {
            corner.cut = getOuterEdge(corner.cut, createEdge(-dot(joint, turn.outward) - halfWidth * max(turn.halfCos, 0), turn.outward));
            corner.isPastHalfTurn = corner.isPastHalfTurn || turn.halfCos < 0;
        }
    }

    return corner;
}

Edge getJoinedEdge(PathSegment segment, uint join, float2 joint, float halfWidth, PathTaper before, PathTaper after, Edge edge, Edge otherEdge, bool isPastEdge, bool isPastOtherEdge, bool isWhole)
{
    bool isInOther = isPastEdge || (isWhole && otherEdge.distance < edge.distance);
    if (isInOther && !isPastOtherEdge)
    {
        edge = otherEdge;
    }

    bool isInJoin = isPastEdge && isPastOtherEdge;
    if (getPathJoin(join, before, after) == roundJoin)
    {
        return isInJoin ? getRoundEndEdge(joint, before.direction, halfWidth) : edge;
    }

    PathCorner corner = getPathCorner(segment, join, joint, halfWidth, before, after);
    if (isInJoin && segment.isTapered && corner.outerSide != 0)
    {
        edge = getJointEdge(before, joint, halfWidth, corner.outerSide);
        otherEdge = getJointEdge(after, joint, halfWidth, corner.outerSide);
    }

    if (isInJoin)
    {
        edge = corner.isPastHalfTurn ? getRoundEndEdge(joint, corner.cut.outward, halfWidth) : getOuterEdge(edge, otherEdge);
    }

    bool isInCorner = !segment.isTapered || isInJoin || dot(joint, joint) <= halfWidth * halfWidth;
    return isInCorner ? getOuterEdge(edge, corner.cut) : edge;
}

float getHalfWidth(PathSegment segment, float beforeStart, float afterEnd)
{
    if (!segment.isTapered)
    {
        return segment.startHalfWidth;
    }

    if (beforeStart >= 0 || afterEnd >= 0)
    {
        return beforeStart >= 0 ? segment.startHalfWidth : segment.endHalfWidth;
    }

    return lerp(segment.startHalfWidth, segment.endHalfWidth, beforeStart / (beforeStart + afterEnd));
}

Edge getPathSegmentEdge(PathSegment segment, float2 position, PathSpace space, bool2 hasWholeEnds, out float halfWidth)
{
    float2 start = toSpace(space, segment.start - position);
    float2 end = toSpace(space, segment.end - position);
    PathTaper taper = getTaper(segment, space);
    float2 direction = taper.direction;
    float side = getSide(taper, start);
    float beforeStart = getBeforeStart(taper, start, side);
    float afterEnd = getAfterEnd(taper, end, side);
    halfWidth = getHalfWidth(segment, beforeStart, afterEnd);
    bool isStart = segment.toPrevious == 0;
    bool isEnd = segment.toNext == 0;
    float beforeCap = dot(start, direction);
    float afterCap = -dot(end, direction);
    bool isInPrevious = !isStart && beforeStart > 0 && !hasWholeEnds.x;
    bool isInRoundStart = isStart && segment.startCap == roundCap && beforeStart > 0;
    bool isInRoundEnd = isEnd && segment.endCap == roundCap && afterEnd > 0;
    bool isInStartCap = isStart && segment.startCap != roundCap && beforeCap > 0;
    bool isInEndCap = isEnd && segment.endCap != roundCap && afterCap > 0;
    if (isInPrevious && !(segment.isTapered && isInEndCap))
    {
        return createEdge(farAway, direction);
    }

    Edge edge = getTaperEdge(taper, start, side);
    if (isInRoundStart || isInRoundEnd)
    {
        edge = getRoundEndEdge(isInRoundStart ? start : end, direction, isInRoundStart ? segment.startHalfWidth : segment.endHalfWidth);
    }
    else if (isInStartCap || isInEndCap)
    {
        float capHalfWidth = isInStartCap ? segment.startHalfWidth : segment.endHalfWidth;
        edge = createEdge(abs(dot(start, taper.across)) - capHalfWidth, taper.across * side);
    }

    float lengthScale = getLengthScale(taper, segment.start, segment.end);
    Edge pastStart = createEdge((isStart ? beforeCap : min(beforeCap, 0)) - segment.lengthBefore * lengthScale, -direction);
    Edge pastEnd = createEdge((isEnd ? afterCap : min(afterCap, 0)) - segment.lengthAfter * lengthScale, direction);
    bool isPastStartCap = segment.isTapered && segment.startCap != roundCap && beforeCap > 0;
    bool isPastEndCap = segment.isTapered && segment.endCap != roundCap && afterCap > 0;
    bool isStartWhole = segment.isTapered && hasWholeEnds.x;
    bool isEndWhole = segment.isTapered && hasWholeEnds.y;
    if (!isEnd && !isInRoundStart && (afterEnd > 0 || segment.endJoin != roundJoin || isEndWhole || isPastEndCap))
    {
        PathTaper next = getNextTaper(segment, space);
        float nextSide = getSide(next, end);
        bool isBeforeNext = getBeforeStart(next, end, nextSide) > -pathJointOverlap * segment.endHalfWidth;
        bool isInNext = afterEnd > 0 && !isBeforeNext && !hasWholeEnds.y;
        if (isInNext && !(segment.isTapered && isInStartCap))
        {
            return createEdge(farAway, direction);
        }

        Edge capEdge = edge;
        edge = getJoinedEdge(segment, segment.endJoin, end, segment.endHalfWidth, taper, next, edge, getTaperEdge(next, end, nextSide), afterEnd > 0, isBeforeNext, isEndWhole);
        if (segment.isTapered && isInStartCap && (isInNext || capEdge.distance < edge.distance))
        {
            edge = capEdge;
        }

        if (segment.isTapered && (afterEnd > 0 || afterCap > 0))
        {
            float lengthPastEnd = segment.lengthAfter * getLengthScale(next, segment.end, segment.next);
            pastEnd = createEdge(-dot(end, next.direction) - lengthPastEnd, next.direction);
        }
    }

    if (!isStart && !isInPrevious && !isInRoundEnd && (beforeStart > 0 || segment.startJoin != roundJoin || isStartWhole || isPastStartCap))
    {
        PathTaper previous = getPreviousTaper(segment, space);
        float previousSide = getSide(previous, start);
        bool isAfterPrevious = !segment.isTapered || getAfterEnd(previous, start, previousSide) > 0;
        Edge previousEdge = getTaperEdge(previous, toSpace(space, segment.previous - position), previousSide);
        edge = getJoinedEdge(segment, segment.startJoin, start, segment.startHalfWidth, previous, taper, edge, previousEdge, beforeStart > 0, isAfterPrevious, isStartWhole);
        if (segment.isTapered && (beforeStart > 0 || beforeCap > 0))
        {
            float lengthPastStart = segment.lengthBefore * getLengthScale(previous, segment.previous, segment.start);
            pastStart = createEdge(dot(start, previous.direction) - lengthPastStart, -previous.direction);
        }
    }

    if (segment.startCap != roundCap)
    {
        float pastCap = segment.startCap == flatCap ? 0 : segment.firstHalfWidth;
        pastStart.distance -= pastCap;
        edge = getOuterEdge(edge, pastStart);
    }

    if (segment.endCap != roundCap)
    {
        float pastCap = segment.endCap == flatCap ? 0 : segment.lastHalfWidth;
        pastEnd.distance -= pastCap;
        edge = getOuterEdge(edge, pastEnd);
    }

    return edge;
}

PathDash getPathDash(ShapeDash values, uint variant, float pathLength)
{
    PathDash dash;
    dash.period = values.period;
    dash.length = (values.steps & 0xFFFF) / stepsPerPeriod * dash.period;
    dash.offset = (values.steps >> 16) / stepsPerPeriod * dash.period;
    dash.pathLength = pathLength;
    dash.tolerance = (min(dash.period, dash.pathLength) + dash.pathLength) / stepsPerPeriod;
    dash.isFlat = (variant & hasFlatDashes) != 0;
    dash.hasEnds = (variant & hasDashesWithEnds) != 0;
    return dash;
}

DashPlace getDashPlace(PathDash dash, float along)
{
    float pastPathEnd = dash.length > 0 ? -dash.tolerance : dash.tolerance;
    if (dash.hasEnds && dash.length > 0)
    {
        along = clamp(along, 2 * dash.tolerance, dash.pathLength - 2 * dash.tolerance);
    }

    DashPlace place;
    place.along = along;
    place.start = dash.offset + floor((along - dash.offset) / dash.period) * dash.period;
    place.end = place.start + dash.length;
    place.nextStart = place.start + dash.period;
    place.isInDash = along <= place.end;
    place.hasStart = !dash.hasEnds || place.start > dash.tolerance;
    place.hasEnd = !dash.hasEnds || (place.isInDash ? place.end < dash.pathLength - dash.tolerance : place.end > -pastPathEnd);
    place.hasNext = !dash.hasEnds || place.nextStart < dash.pathLength + pastPathEnd;
    return place;
}

float getSharpness(float periodPixels)
{
    return saturate(periodPixels - 1);
}

float getDashCoverage(float coverage, float solidCoverage, float dashPixels, float gapPixels, float periodPixels)
{
    float meanOfDashes = saturate(dashPixels / periodPixels);
    float leastCoverage = solidCoverage * saturate(1 - gapPixels);
    float dashCoverage = max(min(coverage, dashPixels), leastCoverage);
    return lerp(solidCoverage * meanOfDashes, dashCoverage, getSharpness(periodPixels));
}

float getPathLength(PathSegment segment)
{
    return segment.lengthBefore + distance(segment.start, segment.end) + segment.lengthAfter;
}

float3 fromPixel(PathView view, float2 position)
{
    return view.isOnImage ? toImage(view.axes, view.pixel, position) : float3(toSpace(view.space, position - view.pixel.position), 1);
}

PathCut getPathCut(PathDash dash, int index, float alongSegment, PathView view, float side)
{
    PathSegment segment = getPathSegment(drawing.shapes[index], true);
    float segmentLength = distance(segment.start, segment.end);
    for (uint step = 0; step < mostSegmentsToCut; step++)
    {
        float towardDash = alongSegment - side * dash.tolerance;
        int toCut = towardDash < 0 ? segment.toPrevious : towardDash > segmentLength ? segment.toNext : 0;
        if (toCut == 0)
        {
            break;
        }

        bool isBefore = towardDash < 0;
        alongSegment -= isBefore ? 0 : segmentLength;
        index += toCut;
        segment = getPathSegment(drawing.shapes[index], true);
        segmentLength = distance(segment.start, segment.end);
        alongSegment += isBefore ? segmentLength : 0;
    }

    float share = alongSegment / segmentLength;
    PathCut cut;
    float3 start = fromPixel(view, segment.start);
    float3 end = fromPixel(view, segment.end);
    if (min(start.z, end.z) <= smallestDepth)
    {
        view.isOnImage = false;
        start = fromPixel(view, segment.start);
        end = fromPixel(view, segment.end);
    }

    cut.toCut = fromPixel(view, lerp(segment.start, segment.end, share)).xy;
    cut.direction = normalize(end.xy - start.xy);
    float shareInView = saturate(share) * end.z / lerp(start.z, end.z, saturate(share));
    cut.halfWidth = lerp(segment.startHalfWidth, segment.endHalfWidth, shareInView);
    return cut;
}

Edge getCutEdge(PathDash dash, PathPart part, int index, float lengthBefore, PathView view, float atCut, float pastCutOnPath, bool isInDash, float side)
{
    PathCut cut = getPathCut(dash, index, atCut - lengthBefore, view, side);
    if (!dash.isFlat)
    {
        return getRoundEndEdge(cut.toCut, cut.direction * side, cut.halfWidth);
    }

    float pastCut = -dot(cut.toCut, cut.direction) * side;
    if (!isInDash)
    {
        return createEdge(max(pastCut, pastCutOnPath), cut.direction * side);
    }

    float partEnd = part.lengthBefore + distance(part.start, part.end);
    bool isCutOnPart = atCut >= part.lengthBefore - dash.tolerance && atCut <= partEnd + dash.tolerance;
    return createEdge(isCutOnPart ? pastCut : min(pastCut, pastCutOnPath), cut.direction * side);
}

Edge getInnerEdge(Edge first, Edge second)
{
    if (first.distance < second.distance)
    {
        return first;
    }

    return second;
}

DashedEdge getDashedPartEdge(PathDash dash, PathPart part, int index, float lengthBeforeIndex, PathView view, bool isNeighbor)
{
    float3 start = fromPixel(view, part.start);
    float3 end = fromPixel(view, part.end);
    float2 startToEnd = end.xy - start.xy;
    float partLength = distance(part.start, part.end);
    float lengthInSpace = length(startToEnd);
    float lengthScale = length(toSpace(view.space, part.end - part.start)) / partLength;
    float2 direction = startToEnd / lengthInSpace;
    float2 across = float2(-direction.y, direction.x);
    float share = -dot(start.xy, direction) / lengthInSpace;
    float beside = -dot(start.xy, across);
    float pastSide = abs(beside) - lerp(part.startHalfWidth, part.endHalfWidth, saturate(share));
    float shareOnPlane = saturate(share) * start.z / lerp(end.z, start.z, saturate(share));
    float along = part.lengthBefore + shareOnPlane * partLength;
    DashPlace place = getDashPlace(dash, along);
    along = place.along;
    DashedEdge dashed;
    dashed.direction = direction;
    dashed.lengthScale = lengthScale;
    dashed.edge = createEdge(farAway, direction);
    if (isNeighbor && (!place.isInDash || share < 0 || share > 1))
    {
        return dashed;
    }

    if (place.isInDash)
    {
        dashed.edge = createEdge(-farAway, direction);
        if (isNeighbor)
        {
            dashed.edge = createEdge(pastSide, across * (beside < 0 ? -1 : 1));
        }

        if (place.hasStart && (dash.isFlat || along - place.start <= dash.tolerance))
        {
            dashed.edge = getOuterEdge(dashed.edge, getCutEdge(dash, part, index, lengthBeforeIndex, view, place.start, (place.start - along) * lengthScale, true, -1));
        }

        if (place.hasEnd && (dash.isFlat || place.end - along <= dash.tolerance))
        {
            dashed.edge = getOuterEdge(dashed.edge, getCutEdge(dash, part, index, lengthBeforeIndex, view, place.end, (along - place.end) * lengthScale, true, 1));
        }

        return dashed;
    }

    if (place.hasEnd)
    {
        dashed.edge = getInnerEdge(dashed.edge, getCutEdge(dash, part, index, lengthBeforeIndex, view, place.end, (along - place.end) * lengthScale, false, 1));
    }

    if (place.hasNext)
    {
        dashed.edge = getInnerEdge(dashed.edge, getCutEdge(dash, part, index, lengthBeforeIndex, view, place.nextStart, (place.nextStart - along) * lengthScale, false, -1));
    }

    return dashed;
}

DashedEdge getDashedEdge(PathDash dash, PathSegment segment, int index, PathView view)
{
    PathPart part;
    part.start = segment.start;
    part.end = segment.end;
    part.startHalfWidth = segment.startHalfWidth;
    part.endHalfWidth = segment.endHalfWidth;
    part.lengthBefore = segment.lengthBefore;
    DashedEdge dashed = getDashedPartEdge(dash, part, index, segment.lengthBefore, view, false);
    if (segment.toPrevious != 0)
    {
        PathPart previous;
        previous.start = segment.previous;
        previous.end = segment.start;
        previous.startHalfWidth = segment.previousHalfWidth;
        previous.endHalfWidth = segment.startHalfWidth;
        previous.lengthBefore = segment.lengthBefore - distance(segment.previous, segment.start);
        dashed.edge = getInnerEdge(dashed.edge, getDashedPartEdge(dash, previous, index, segment.lengthBefore, view, true).edge);
    }

    if (segment.toNext != 0)
    {
        PathPart next;
        next.start = segment.end;
        next.end = segment.next;
        next.startHalfWidth = segment.endHalfWidth;
        next.endHalfWidth = segment.nextHalfWidth;
        next.lengthBefore = segment.lengthBefore + distance(segment.start, segment.end);
        dashed.edge = getInnerEdge(dashed.edge, getDashedPartEdge(dash, next, index, segment.lengthBefore, view, true).edge);
    }

    return dashed;
}

float getUnitsAcrossPixel(float2 outward, float2 acrossPixelX, float2 acrossPixelY)
{
    return max(length(float2(dot(outward, acrossPixelX), dot(outward, acrossPixelY))), smallest);
}

float getPixelsPastCircle(float2 fromMiddle, float radius, bool isInPixels, PathSpace pixelSpace, float2 acrossPixelX, float2 acrossPixelY)
{
    float2 displacement = fromMiddle;
    float unitsPerPixel = 1;
    if (isInPixels)
    {
        displacement = toSpace(pixelSpace, fromMiddle);
    }

    float distance = length(displacement);
    if (!isInPixels && distance > 0)
    {
        unitsPerPixel = getUnitsAcrossPixel(displacement / distance, acrossPixelX, acrossPixelY);
    }

    return (distance - radius) / unitsPerPixel;
}

Edge getEdgeOfKind(Rasterized rasterized, float2 acrossPixelX, float2 acrossPixelY)
{
    float2 fromCenter = rasterized.fromCenter;
    float4 values = rasterized.kindValues;
    float cornerRadius = rasterized.cornerRadii.x;
    Edge edge;
    switch (rasterized.kind)
    {
        case ellipseKind:
            return getEllipseEdge(fromCenter, rasterized.halfSize);
        case rectangleChamferedKind:
            return getRectangleChamferedEdge(fromCenter, rasterized.halfSize, values);
        case starKind:
            edge = getStarEdge(fromCenter, float2(values.x, 0), values.yz, values.w);
            edge.distance -= cornerRadius;
            return edge;
        case triangleKind:
            edge = getTriangleEdge(fromCenter, values.xy, values.zw);
            edge.distance -= cornerRadius;
            return edge;
        case roundArcKind:
            return getRoundArcEdge(fromCenter, values.x, values.y, values.zw);
        default:
            float2 outward = any(fromCenter != 0) ? normalize(fromCenter) : float2(1, 0);
            float outset = rasterized.outsetPixels * getUnitsAcrossPixel(outward, acrossPixelX, acrossPixelY);
            return getFlatArcEdge(fromCenter, values.x, values.y + outset, values.zw);
    }
}

PathCoverage getPathCoverage(Rasterized rasterized, bool isTapered, bool isDashed)
{
    Shape shape = drawing.shapes[rasterized.shapeIndex];
    ShapeAxes axes = getShapeAxes(shape);
    PathPixel pixel = getPathPixel(axes, rasterized.fromCenter);
    bool isInPixels = rasterized.widthUnit == pixelsUnit;
    bool hasPerspective = axes.right.w != 0 || axes.up.w != 0;
    PathSpace space = getPlaneSpace();
    if (isInPixels)
    {
        space = createPixelSpace(pixel.acrossPixelX, pixel.acrossPixelY);
    }

    pixel.acrossPixelX *= rasterized.edgePixels;
    pixel.acrossPixelY *= rasterized.edgePixels;
    PathCoverage coverage;
    coverage.distance = farAway;
    coverage.unitsPerPixel = 1;
    coverage.halfWidth = 0;
    coverage.solidDistance = farAway;
    coverage.borderDistance = farAway;
    coverage.borderUnitsPerPixel = 1;
    coverage.dashPixels = 0;
    coverage.gapPixels = 0;
    coverage.periodPixels = 1;
    float nearestDistance = farAway;
    int nearest = -1;
    int index = int(rasterized.shapeIndex) + int(rasterized.halfSize.x);
    uint count = uint(rasterized.halfSize.y);
    int2 toCutNeighbors = int2(rasterized.kindValues.xy);
    bool2 hasWholeEnds = count == 1 && toCutNeighbors != 0;
    for (uint neighbor = 0; neighbor < count; neighbor++)
    {
        Shape neighborShape = drawing.shapes[index];
        PathSegment segment = getPathSegment(neighborShape, isTapered);
        PathSegment segmentOnPlane = segment;
        PathSpace segmentSpace = space;
        float2 position = pixel.position;
        bool isOnImage = isTapered && isInPixels && hasPerspective && tryPutOnImage(segment, axes, pixel);
        if (isOnImage)
        {
            segmentSpace = getPlaneSpace();
            position = 0;
        }

        float halfWidth;
        Edge edge = getPathSegmentEdge(segment, position, segmentSpace, hasWholeEnds, halfWidth);
        float unitsPerPixel = isInPixels ? rasterized.edgePixels : getUnitsAcrossPixel(edge.outward, pixel.acrossPixelX, pixel.acrossPixelY);
        float distance = edge.distance / unitsPerPixel;
        float solidDistance = distance;
        float borderDistance = distance;
        float borderUnitsPerPixel = unitsPerPixel;
        float dashPixels = 0;
        float gapPixels = 0;
        float periodPixels = 1;
        if (isDashed && distance < 1)
        {
            PathDash dash = getPathDash(drawing.dashes[index], uint(neighborShape.variant), getPathLength(segmentOnPlane));
            PathView view;
            view.axes = axes;
            view.pixel = pixel;
            view.space = space;
            view.isOnImage = isOnImage;
            DashedEdge dashed = getDashedEdge(dash, segmentOnPlane, index, view);
            float dashedUnitsPerPixel = isInPixels ? rasterized.edgePixels : getUnitsAcrossPixel(dashed.edge.outward, pixel.acrossPixelX, pixel.acrossPixelY);
            float dashedDistance = dashed.edge.distance / dashedUnitsPerPixel;
            distance = max(distance, dashedDistance);
            if (dashedDistance + rasterized.borderWidth / dashedUnitsPerPixel > solidDistance + rasterized.borderWidth / unitsPerPixel)
            {
                borderDistance = dashedDistance;
                borderUnitsPerPixel = dashedUnitsPerPixel;
            }

            float pixelsPerLength = dashed.lengthScale / (isInPixels ? rasterized.edgePixels : getUnitsAcrossPixel(dashed.direction, pixel.acrossPixelX, pixel.acrossPixelY));
            dashPixels = (dash.length + (dash.isFlat ? 0 : halfWidth / dashed.lengthScale * pi / 2)) * pixelsPerLength;
            gapPixels = (dash.period - dash.length) * pixelsPerLength;
            periodPixels = dash.period * pixelsPerLength;
        }

        float visibleDistance = lerp(solidDistance, distance, getSharpness(periodPixels));
        if (visibleDistance < nearestDistance || (visibleDistance == nearestDistance && index < nearest))
        {
            nearest = index;
            nearestDistance = visibleDistance;
            coverage.distance = distance;
            coverage.unitsPerPixel = unitsPerPixel;
            coverage.halfWidth = halfWidth;
            coverage.solidDistance = solidDistance;
            coverage.borderDistance = borderDistance;
            coverage.borderUnitsPerPixel = borderUnitsPerPixel;
            coverage.dashPixels = dashPixels;
            coverage.gapPixels = gapPixels;
            coverage.periodPixels = periodPixels;
        }

        index += segment.toNext;
    }

    int toNearest = nearest - int(rasterized.shapeIndex);
    coverage.isDrawnByThis = toNearest == 0 || any(toCutNeighbors == toNearest);
    return coverage;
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
    float2 coordinate = lerp(rasterized.kindValues.xy, rasterized.kindValues.zw, share);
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

bool isAwayFromEdges(Rasterized rasterized, float mostUnitsPerPixel, float reach)
{
    float4 radii = rasterized.cornerRadii;
    float largestRadius = max(max(radii.x, radii.y), max(radii.z, radii.w));
    float borderUnits = rasterized.widthUnit == pixelsUnit ? rasterized.borderWidth * mostUnitsPerPixel : rasterized.borderWidth;
    float2 toSides = rasterized.halfSize - abs(rasterized.fromCenter);
    return min(toSides.x, toSides.y) > max(largestRadius, borderUnits) + mostUnitsPerPixel + reach;
}

Rasterized rasterize(Shape shape, uint shapeIndex, ShapeAxes axes, float2 fromCenter)
{
    float4 color = unpackUnorm4x8ToFloat(shape.color);
    float edgePixels = getEdgePixels(shape.edgePixels);
    Rasterized rasterized;
    rasterized.position = getPositionOnPlane(axes, fromCenter);
    rasterized.fromCenter = fromCenter;
    rasterized.halfSize = shape.halfSize;
    rasterized.cornerRadii = min(shape.cornerRadii, min(shape.halfSize.x, shape.halfSize.y));
    rasterized.outsetPixels = shape.outsetPixels / edgePixels;
    rasterized.color = toTargetColor(color);
    rasterized.borderColor = toTargetColor(unpackUnorm4x8ToFloat(shape.borderColor));
    rasterized.widthUnit = getWidthUnit(shape);
    rasterized.borderWidth = shape.borderWidth / (rasterized.widthUnit == pixelsUnit ? edgePixels : 1);
    rasterized.edgePixels = edgePixels;
    rasterized.kindValues = shape.kindValues;
    rasterized.kind = shape.kind;
    rasterized.distanceRange = shape.distanceRange;
    rasterized.deviation = shape.deviation;
    rasterized.darkness = getDarkness(color.rgb);
    rasterized.shapeIndex = shapeIndex;
    rasterized.gradientIndices.x = (shape.variant & hasGradient) != 0 ? shape.color : 0;
    rasterized.gradientIndices.y = (shape.variant & hasBorderGradient) != 0 ? shape.borderColor : 0;
    return rasterized;
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    uint shapeIndex = drawing.firstShape + instanceIndex;
    Shape shape = drawing.shapes[shapeIndex];
    ShapeAxes axes = getShapeAxes(shape);
    float4 center = axes.center;
    float4 right = axes.right;
    float4 up = axes.up;

    float2 corner = corners[vertexIndex];
    float2 fromCenter = corner * shape.halfSize;
    if ((shape.variant & sliceMask) > 0)
    {
        fromCenter = getRingCorner(shape, corner, center, right, up);
    }
    else if (shape.kind == shadowKind)
    {
        fromCenter += corner * shape.deviation * deviationsInShadow;
    }
    else if (shape.kind != symbolKind && shape.kind != imageKind)
    {
        float2 unitsPerPixel = getUnitsPerPixel(getPositionOnPlane(axes, fromCenter), right, up, smallestSlant);
        float2 outset = corner * unitsPerPixel * (shape.outsetPixels + fadePixels * getEdgePixels(shape.edgePixels));
        fromCenter += getLongerWhereDeeper(axes, fromCenter, outset);
    }

    fromCenter = clamp(fromCenter, shape.clipMinimum - shape.center, shape.clipMaximum - shape.center);
    return rasterize(shape, shapeIndex, axes, fromCenter);
}

float3 toLinearFromOklab(float3 oklab)
{
    float longWaves = oklab.x + 0.3963377774 * oklab.y + 0.2158037573 * oklab.z;
    float mediumWaves = oklab.x - 0.1055613458 * oklab.y - 0.0638541728 * oklab.z;
    float shortWaves = oklab.x - 0.0894841775 * oklab.y - 1.2914855480 * oklab.z;
    float3 waves = float3(longWaves, mediumWaves, shortWaves);
    float3 light = waves * waves * waves;
    float red = dot(light, float3(4.0767416621, -3.3077115913, 0.2309699292));
    float green = dot(light, float3(-1.2684380046, 2.6097574011, -0.3413193965));
    float blue = dot(light, float3(-0.0041960863, -0.7034186147, 1.7076147010));
    return saturate(float3(red, green, blue));
}

GradientPosition getGradientPosition(Shape shape, ShapeGradient gradient, Rasterized rasterized, bool isPath, float2 acrossPixelX, float2 acrossPixelY)
{
    float2 right = shape.right;
    float2 center = shape.center;
    if (gradient.isOnShape != 0)
    {
        float rotation = isPath ? 0 : shape.hue;
        float2 rotated = float2(cos(rotation), sin(rotation));
        right = isPath ? float2(1, 0) : float2(dot(right, rotated), rotated.x * right.y - rotated.y * right.x);
        bool isAroundCenter = isPath || (shape.variant & isBlurred) != 0;
        center = isAroundCenter ? 0 : float2(shape.distanceRange, shape.deviation);
    }

    float2 up = float2(-right.y, right.x);
    GradientPosition position;
    position.fromStart = center - gradient.start + right * rasterized.fromCenter.x + up * rasterized.fromCenter.y;
    position.acrossPixelX = right * acrossPixelX.x + up * acrossPixelX.y;
    position.acrossPixelY = right * acrossPixelY.x + up * acrossPixelY.y;
    return position;
}

GradientShare createGradientShare(float share, float2 steepest, GradientPosition position)
{
    GradientShare result;
    result.share = share;
    result.sharePerPixel = getUnitsAcrossPixel(steepest, position.acrossPixelX, position.acrossPixelY);
    return result;
}

GradientShare getGradientShare(ShapeGradient gradient, GradientPosition position)
{
    if (gradient.kind == linearGradient)
    {
        return createGradientShare(dot(position.fromStart, gradient.towardEnd), gradient.towardEnd, position);
    }

    float2 towardEnd = gradient.towardEnd;
    float2 aside = float2(-towardEnd.y, towardEnd.x);
    float2 fromStart = float2(dot(position.fromStart, towardEnd), dot(position.fromStart, aside));
    float distance = length(fromStart);
    float2 outward = distance > 0 ? fromStart / distance : float2(1, 0);
    float2 turning = float2(-outward.y, outward.x) / (2 * pi * max(distance, smallest));
    float2 fromAxes = abs(fromStart);
    float2 alongX = float2(1, 0);
    float2 alongY = float2(0, 1);
    bool isMirrored = gradient.repeat == mirroredGradient || gradient.repeat == smoothlyMirroredGradient;
    float sharesPerWinding = isMirrored ? 2 : 1;
    float share = 0;
    float2 steepest = 0;
    switch (gradient.kind)
    {
        case radialGradient:
            share = distance;
            steepest = outward;
            break;
        case conicalGradient:
            share = atan2(outward.y, outward.x) / (2 * pi);
            steepest = turning;
            break;
        case squareGradient:
            share = max(fromAxes.x, fromAxes.y);
            steepest = fromAxes.x > fromAxes.y ? alongX : alongY;
            break;
        case crossGradient:
            share = min(fromAxes.x, fromAxes.y);
            steepest = fromAxes.x > fromAxes.y ? alongY : alongX;
            break;
        case spiralClockwiseGradient:
            share = (distance + atan2(outward.y, outward.x) / (2 * pi)) * sharesPerWinding;
            steepest = (outward + turning) * sharesPerWinding;
            break;
        case spiralCounterclockwiseGradient:
            share = (distance - atan2(outward.y, outward.x) / (2 * pi)) * sharesPerWinding;
            steepest = (outward - turning) * sharesPerWinding;
            break;
    }

    return createGradientShare(share, steepest.x * towardEnd + steepest.y * aside, position);
}

GradientWindow getGradientWindow(ShapeGradient gradient, GradientShare atPixel)
{
    bool startsAtCenter = gradient.kind == radialGradient || gradient.kind == squareGradient || gradient.kind == crossGradient;
    bool restarts = gradient.repeat == restartedGradient;
    bool isMirrored = gradient.repeat == mirroredGradient || gradient.repeat == smoothlyMirroredGradient;
    bool isAtCenter = startsAtCenter && atPixel.share < 0.5 && atPixel.sharePerPixel < 1;
    float width = max(atPixel.sharePerPixel, smallestShare);
    float middle = atPixel.share;
    if (restarts)
    {
        width = min(width, 1);
        middle -= floor(middle);
    }
    else if (isMirrored)
    {
        width = min(width, 2);
        middle = abs(middle - 2 * round(middle / 2));
    }

    float before = max(width / 2 - middle, 0);
    float after = max(middle + width / 2 - 1, 0);
    GradientWindow window;
    window.inside = saturate(float2(middle - width / 2, middle + width / 2));
    window.beforeStart = 0;
    window.pastEnd = 0;
    window.startColorWidth = 0;
    window.endColorWidth = 0;
    window.isInside = before == 0 && after == 0;
    if (restarts && !isAtCenter)
    {
        window.beforeStart = float2(1 - before, 1);
        window.pastEnd = float2(0, after);
    }
    else if (isMirrored)
    {
        window.beforeStart = float2(0, before);
        window.pastEnd = float2(1 - after, 1);
    }
    else if (startsAtCenter)
    {
        window.beforeStart = float2(0, min(before, 1));
        window.endColorWidth = after + max(before - 1, 0);
    }
    else
    {
        window.startColorWidth = before;
        window.endColorWidth = after;
    }

    return window;
}

float3 getMeanShares(ShapeGradient gradient, float3 starts, float3 ends)
{
    float3 middles = (starts + ends) / 2;
    if (gradient.repeat != smoothlyMirroredGradient)
    {
        return middles;
    }

    float3 halfAngles = (ends - starts) * pi / 2;
    float3 flattening = select(halfAngles > smallestTurn, sin(halfAngles) / max(halfAngles, smallestTurn), 1);
    return 0.5 - 0.5 * cos(middles * pi) * flattening;
}

float getShareOfEndColor(ShapeGradient gradient, GradientShare atPixel)
{
    GradientWindow window = getGradientWindow(gradient, atPixel);
    float3 starts = float3(window.inside.x, window.beforeStart.x, window.pastEnd.x);
    float3 ends = float3(window.inside.y, window.beforeStart.y, window.pastEnd.y);
    float sum = dot(ends - starts, getMeanShares(gradient, starts, ends)) + window.endColorWidth;
    float width = dot(ends - starts, 1) + window.startColorWidth + window.endColorWidth;
    return sum / width;
}

float4 getMixOfStops(ShapeGradient gradient, GradientShare atPixel)
{
    GradientWindow window = getGradientWindow(gradient, atPixel);
    uint first = 0;
    while (window.isInside && first < gradient.stopCount && drawing.gradientStops[gradient.firstStop + first].position <= window.inside.x)
    {
        first++;
    }

    float4 color = gradient.startColor;
    float position = 0;
    float colorShare = 0;
    if (first > 0)
    {
        ShapeGradientStop stop = drawing.gradientStops[gradient.firstStop + first - 1];
        color = stop.color;
        position = stop.position;
        colorShare = stop.colorShare;
    }

    float3 starts = float3(window.inside.x, window.beforeStart.x, window.pastEnd.x);
    float3 ends = float3(window.inside.y, window.beforeStart.y, window.pastEnd.y);
    float4 sum = gradient.startColor * window.startColorWidth + gradient.endColor * window.endColorWidth;
    for (uint index = first; index <= gradient.stopCount && !(window.isInside && position >= window.inside.y); index++)
    {
        float4 nextColor = gradient.endColor;
        float nextPosition = 1;
        float nextColorShare = 1;
        if (index < gradient.stopCount)
        {
            ShapeGradientStop stop = drawing.gradientStops[gradient.firstStop + index];
            nextColor = stop.color;
            nextPosition = stop.position;
            nextColorShare = stop.colorShare;
        }

        float3 partStarts = clamp(starts, position, nextPosition);
        float3 partEnds = clamp(ends, position, nextPosition);
        float3 partWidths = partEnds - partStarts;
        float3 shares = saturate((getMeanShares(gradient, partStarts, partEnds) - colorShare) / max(nextColorShare - colorShare, smallest));
        sum += color * dot(partWidths, 1) + (nextColor - color) * dot(partWidths, shares);
        color = nextColor;
        position = nextPosition;
        colorShare = nextColorShare;
    }

    float width = dot(ends - starts, 1) + window.startColorWidth + window.endColorWidth;
    return sum / width;
}

float4 getShapeGradientColor(uint gradientIndex, Shape shape, Rasterized rasterized, bool isPath, float2 acrossPixelX, float2 acrossPixelY)
{
    ShapeGradient gradient = drawing.gradients[gradientIndex];
    GradientPosition position = getGradientPosition(shape, gradient, rasterized, isPath, acrossPixelX, acrossPixelY);
    GradientShare atPixel = getGradientShare(gradient, position);
    float4 mixed;
    if (gradient.stopCount > 0)
    {
        mixed = getMixOfStops(gradient, atPixel);
    }
    else
    {
        mixed = lerp(gradient.startColor, gradient.endColor, getShareOfEndColor(gradient, atPixel));
    }

    float3 linearColor = toLinearFromOklab(mixed.rgb / max(mixed.a, smallest));
    return float4(drawing.convertsToLinear != 0 ? linearColor : toSrgb(linearColor), mixed.a);
}

void setGradientColors(inout Rasterized rasterized, bool isPath, float2 acrossPixelX, float2 acrossPixelY)
{
    uint2 indices = rasterized.gradientIndices;
    if (all(indices == 0))
    {
        return;
    }

    Shape shape = drawing.shapes[rasterized.shapeIndex];
    if (indices.x != 0)
    {
        rasterized.color = getShapeGradientColor(indices.x, shape, rasterized, isPath, acrossPixelX, acrossPixelY);
    }

    if (indices.y != 0)
    {
        rasterized.borderColor = getShapeGradientColor(indices.y, shape, rasterized, isPath, acrossPixelX, acrossPixelY);
    }
}

float getBorderPixels(Rasterized rasterized, float unitsPerPixel)
{
    return rasterized.widthUnit == pixelsUnit ? rasterized.borderWidth : rasterized.borderWidth / unitsPerPixel;
}

float getBorderShare(Rasterized rasterized, float distance, float unitsPerPixel)
{
    return rasterized.borderWidth > 0 ? saturate(0.5 + distance + getBorderPixels(rasterized, unitsPerPixel)) : 0;
}

float4 getBorderedColor(Rasterized rasterized, float border, float coverage)
{
    float opacity = lerp(rasterized.color.a, rasterized.borderColor.a, border);
    float3 blended = lerp(rasterized.color.rgb * rasterized.color.a, rasterized.borderColor.rgb * rasterized.borderColor.a, border);
    return float4(blended / max(opacity, smallest), opacity * coverage);
}

OutlineCorner getOutlineCorner(Rasterized rasterized, Shape shape, int index)
{
    float4 values = rasterized.kindValues;
    float cornerRadius = rasterized.cornerRadii.x;
    OutlineCorner corner;
    corner.radius = cornerRadius;
    if (rasterized.kind == rectangleKind)
    {
        corner.position = rectangleCorners[index & 3] * rasterized.halfSize;
        corner.radius = rasterized.cornerRadii[index & 3];
        return corner;
    }

    if (rasterized.kind == rectangleChamferedKind)
    {
        int cornerIndex = (index >> 1) & 3;
        bool isCutEnd = (index & 1) != 0;
        float2 position = rectangleCorners[cornerIndex];
        float2 along = (rectangleCorners[(cornerIndex + (isCutEnd ? 1 : 3)) & 3] - position) / 2;
        float cut = clamp(values[cornerIndex], shape.halfThickness * smallestCutShare, shape.halfThickness * (1 - smallestCutShare));
        corner.position = position * rasterized.halfSize + along * cut;
        corner.radius = 0;
        return corner;
    }

    if (rasterized.kind == triangleKind)
    {
        int cornerIndex = (index + 3) % 3;
        float scale = 1 - cornerRadius / max(shape.halfThickness, smallest);
        float2 inset = cornerIndex == 0 ? values.xy : cornerIndex == 1 ? values.zw : -(values.xy + values.zw);
        corner.position = inset / scale - float2(shape.distanceRange, shape.deviation);
        return corner;
    }

    float angle = index * values.w;
    float centerToCorner = (index & 1) == 0 ? shape.cornerRadii.z : shape.cornerRadii.w;
    corner.position = float2(cos(angle), sin(angle)) * centerToCorner;
    return corner;
}

float getTangentOfHalfTurn(float2 before, float2 after)
{
    float turn = before.x * after.y - before.y * after.x;
    return turn / max(1 + dot(before, after), smallest);
}

OutlineSide getOutlineSide(Rasterized rasterized, Shape shape, int index)
{
    OutlineCorner start = getOutlineCorner(rasterized, shape, index);
    OutlineCorner end = getOutlineCorner(rasterized, shape, index + 1);
    float2 before = normalize(start.position - getOutlineCorner(rasterized, shape, index - 1).position);
    float2 after = normalize(getOutlineCorner(rasterized, shape, index + 2).position - end.position);

    OutlineSide side;
    side.start = start.position;
    side.sideLength = distance(start.position, end.position);
    side.direction = (end.position - start.position) / side.sideLength;
    side.alongStartCorner = normalize(before + side.direction);
    side.alongEndCorner = normalize(side.direction + after);
    side.tangentsOfHalfTurns = float2(getTangentOfHalfTurn(before, side.direction), getTangentOfHalfTurn(side.direction, after));
    side.halfTurns = atan(side.tangentsOfHalfTurns);
    side.radii = select(side.tangentsOfHalfTurns > 0, float2(start.radius, end.radius), 0);
    float2 cutByCorners = side.radii * side.tangentsOfHalfTurns;
    side.straight = float2(cutByCorners.x, max(side.sideLength - cutByCorners.y, cutByCorners.x));
    side.length = dot(side.radii, side.halfTurns) + side.straight.y - side.straight.x;
    return side;
}

OutlinePlace getPlaceOnSide(OutlineSide side, float2 position)
{
    float2 inward = float2(-side.direction.y, side.direction.x);
    float2 fromStart = float2(dot(position - side.start, side.direction), dot(position - side.start, inward));
    float2 lengthsOfCorners = side.radii * side.halfTurns;
    float straight = clamp(fromStart.x, side.straight.x, side.straight.y);
    float pastStraight = fromStart.x - straight;
    bool isAtEnd = pastStraight > 0;
    float radius = isAtEnd ? side.radii.y : side.radii.x;
    OutlinePlace place;
    place.along = lengthsOfCorners.x + straight - side.straight.x;
    place.pastSide = float2(-fromStart.x, fromStart.x - side.sideLength);
    place.pastNotch = 0;
    place.scale = 1;
    place.direction = side.direction;
    place.distance = length(float2(pastStraight, fromStart.y));
    if (pastStraight != 0 && radius > 0)
    {
        float direction = isAtEnd ? 1 : -1;
        float2 fromCornerCenter = float2(abs(pastStraight), radius - fromStart.y);
        float angle = min(atan2(fromCornerCenter.x, fromCornerCenter.y), isAtEnd ? side.halfTurns.y : side.halfTurns.x);
        float2 outward = float2(sin(angle), cos(angle));
        place.along += direction * angle * radius;
        place.scale = length(fromCornerCenter) / radius;
        place.direction = side.direction * outward.y + inward * outward.x * direction;
        place.distance = distance(fromCornerCenter, outward * radius);
    }

    return place;
}

int getOutlineSideCount(Rasterized rasterized)
{
    switch (rasterized.kind)
    {
        case rectangleKind:
            return 4;
        case rectangleChamferedKind:
            return 8;
        case triangleKind:
            return 3;
        default:
            return 2 * int(round(pi / rasterized.kindValues.w));
    }
}

void measureFromNotch(inout OutlinePlace place, Rasterized rasterized, Shape shape, OutlineSide side, int index)
{
    bool isAtEnd = place.pastSide.y > place.pastSide.x;
    float pastSide = isAtEnd ? place.pastSide.y : place.pastSide.x;
    float tangentOfHalfTurn = isAtEnd ? side.tangentsOfHalfTurns.y : side.tangentsOfHalfTurns.x;
    if (tangentOfHalfTurn > 0 || pastSide < 0)
    {
        return;
    }

    int count = getOutlineSideCount(rasterized);
    int notch = (index + (isAtEnd ? 1 : 0) + count) % count;
    OutlineSide neighbor = getOutlineSide(rasterized, shape, index + (isAtEnd ? 1 : -1));
    float2 pastNeighbor = getPlaceOnSide(neighbor, rasterized.fromCenter).pastSide;
    place.along = notch * getOutlineSide(rasterized, shape, 0).length;
    place.pastNotch = isAtEnd ? float2(pastSide, pastNeighbor.x) : float2(pastNeighbor.y, pastSide);
}

Outline getOutlineOfSides(Rasterized rasterized, Shape shape, float2 acrossPixelX, float2 acrossPixelY)
{
    float2 position = rasterized.fromCenter;
    int count = getOutlineSideCount(rasterized);
    int nearest = 0;
    float lengthBefore = 0;
    Outline outline;
    OutlineSide side;
    if (rasterized.kind == starKind)
    {
        float angle = any(position != 0) ? atan2(position.y, position.x) : 0;
        nearest = clamp(int(floor((angle < 0 ? angle + 2 * pi : angle) / rasterized.kindValues.w)), 0, count - 1);
        side = getOutlineSide(rasterized, shape, nearest);
        outline.nearest = getPlaceOnSide(side, position);
        outline.length = side.length * count;
        lengthBefore = side.length * nearest;
    }
    else
    {
        side = getOutlineSide(rasterized, shape, 0);
        outline.nearest = getPlaceOnSide(side, position);
        outline.length = side.length;
        for (int index = 1; index < count; index++)
        {
            OutlineSide next = getOutlineSide(rasterized, shape, index);
            OutlinePlace place = getPlaceOnSide(next, position);
            if (place.distance < outline.nearest.distance)
            {
                nearest = index;
                side = next;
                outline.nearest = place;
                lengthBefore = outline.length;
            }

            outline.length += next.length;
        }
    }

    float2 fromStart = position - side.start;
    float pastStart = -dot(fromStart, side.alongStartCorner) / getUnitsAcrossPixel(side.alongStartCorner, acrossPixelX, acrossPixelY);
    float pastEnd = dot(fromStart - side.direction * side.sideLength, side.alongEndCorner) / getUnitsAcrossPixel(side.alongEndCorner, acrossPixelX, acrossPixelY);
    bool2 hasCorners = side.tangentsOfHalfTurns > 0;
    pastStart = hasCorners.x ? pastStart : -farAway;
    pastEnd = hasCorners.y ? pastEnd : -farAway;
    bool isNearEnd = pastEnd > pastStart;
    int other = nearest + (isNearEnd ? 1 : -1);
    OutlineSide otherSide = getOutlineSide(rasterized, shape, other);
    outline.other = getPlaceOnSide(otherSide, position);
    outline.pixelsPastNearest = max(pastStart, pastEnd);
    outline.nearest.along += lengthBefore;
    lengthBefore += isNearEnd ? side.length : -otherSide.length;
    outline.other.along += lengthBefore;
    if (rasterized.kind == rectangleChamferedKind)
    {
        OutlineSide next = getOutlineSide(rasterized, shape, other + (isNearEnd ? 1 : -1));
        lengthBefore += isNearEnd ? otherSide.length : -next.length;
        OutlinePlace nextPlace = getPlaceOnSide(next, position);
        nextPlace.along += lengthBefore;
        float2 inward = float2(-side.direction.y, side.direction.x);
        float2 inwardOfNext = float2(-next.direction.y, next.direction.x);
        float pastNearest = dot(fromStart, inward) - dot(position - next.start, inwardOfNext);
        float pixelsPastNearest = pastNearest / getUnitsAcrossPixel(inward - inwardOfNext, acrossPixelX, acrossPixelY);
        if (pixelsPastNearest > outline.pixelsPastNearest)
        {
            outline.pixelsPastNearest = pixelsPastNearest;
            outline.other = nextPlace;
        }
    }

    measureFromNotch(outline.nearest, rasterized, shape, side, nearest);
    return outline;
}

float getEllipseLengthPerRadian(float2 radii, float angle)
{
    return length(radii * float2(sin(angle), cos(angle)));
}

float getEllipseLength(float2 radii, float angle)
{
    float length = 0;
    for (uint step = 0; step < 4; step++)
    {
        float before = getEllipseLengthPerRadian(radii, angle / 2 * (1 - quadraturePositions[step]));
        float after = getEllipseLengthPerRadian(radii, angle / 2 * (1 + quadraturePositions[step]));
        length += quadratureWeights[step] * (before + after);
    }

    return length * angle / 2;
}

float getEllipseAngle(float2 radii, float length, float quarterLength)
{
    float angle = length / quarterLength * pi / 2;
    for (uint step = 0; step < ellipseSteps; step++)
    {
        angle = clamp(angle - (getEllipseLength(radii, angle) - length) / max(getEllipseLengthPerRadian(radii, angle), smallest), 0, pi / 2);
    }

    return angle;
}

Outline getOutlineOfEllipse(Rasterized rasterized, Edge edge, float2 acrossPixelX, float2 acrossPixelY)
{
    bool isTall = rasterized.halfSize.y > rasterized.halfSize.x;
    float2 radii = isTall ? rasterized.halfSize.yx : rasterized.halfSize;
    float2 outward = abs(isTall ? edge.outward.yx : edge.outward);
    float2 onCircle = outward * radii;
    float angle = atan2(onCircle.y, onCircle.x);
    float quarterLength = getEllipseLength(radii, pi / 2);
    float fromLongEnd = getEllipseLength(radii, angle);
    float lengthPerRadian = getEllipseLengthPerRadian(radii, angle);
    float curveRadius = lengthPerRadian * lengthPerRadian * lengthPerRadian / (radii.x * radii.y);
    float fromRight = isTall ? quarterLength - fromLongEnd : fromLongEnd;
    float2 quadrant = select(rasterized.fromCenter < 0, -1, 1);
    float side = quadrant.x * quadrant.y;
    float firstLength = quadrant.x < 0 ? 2 * quarterLength : quadrant.y < 0 ? 4 * quarterLength : 0;
    float2 pixelsToAxes = abs(rasterized.fromCenter.yx) / float2(getUnitsAcrossPixel(float2(0, 1), acrossPixelX, acrossPixelY), getUnitsAcrossPixel(float2(1, 0), acrossPixelX, acrossPixelY));
    bool isNearRight = pixelsToAxes.x < pixelsToAxes.y;

    Outline outline;
    outline.length = 4 * quarterLength;
    outline.pixelsPastNearest = -min(pixelsToAxes.x, pixelsToAxes.y);
    outline.nearest.direction = float2(-edge.outward.y, edge.outward.x);
    outline.nearest.scale = max(1 + edge.distance / curveRadius, 0);
    outline.nearest.distance = abs(edge.distance);
    outline.nearest.along = fromRight;
    outline.nearest.pastSide = 0;
    outline.nearest.pastNotch = 0;
    outline.other = outline.nearest;
    outline.nearest.along = firstLength + side * outline.nearest.along;
    outline.other.along = firstLength + side * (isNearRight ? -outline.other.along : 2 * quarterLength - outline.other.along);
    outline.other.direction *= isNearRight ? float2(-1, 1) : float2(1, -1);
    return outline;
}

Outline getOutlineOfPie(Rasterized rasterized, float2 acrossPixelX, float2 acrossPixelY)
{
    float radius = rasterized.halfSize.x;
    float2 towardEnd = rasterized.kindValues.zw;
    float halfAngle = atan2(towardEnd.y, towardEnd.x);
    float side = rasterized.fromCenter.y < 0 ? -1 : 1;
    float2 position = rasterized.fromCenter * float2(1, side);
    float centerToPosition = length(position);
    float angle = min(atan2(position.y, position.x), halfAngle);
    float alongSide = dot(position, towardEnd);
    float rimLength = halfAngle * radius;
    float halfLength = rimLength + radius;
    float2 outward = float2(cos(angle), sin(angle));
    float2 outwardFromSide = float2(-towardEnd.y, towardEnd.x);
    float2 mirror = float2(1, side);

    OutlinePlace rim;
    rim.along = angle * radius;
    rim.scale = centerToPosition / radius;
    rim.distance = radius - centerToPosition;
    rim.pastSide = 0;
    rim.pastNotch = 0;
    rim.direction = float2(-outward.y, outward.x) * mirror.yx;
    OutlinePlace straight;
    straight.along = rimLength + radius - clamp(alongSide, 0, radius);
    straight.scale = 1;
    straight.distance = alongSide > 0 ? -dot(position, outwardFromSide) : centerToPosition;
    straight.pastSide = 0;
    straight.pastNotch = 0;
    straight.direction = -towardEnd * mirror.yx;

    bool isOnRim = rim.distance < straight.distance;
    float2 towardSeam = (outward - outwardFromSide) * mirror;
    float pixelsToSeam = abs(rim.distance - straight.distance) / getUnitsAcrossPixel(towardSeam, acrossPixelX, acrossPixelY);
    float pixelsToOtherHalf = position.y / getUnitsAcrossPixel(float2(0, 1), acrossPixelX, acrossPixelY);
    bool hasNotch = towardEnd.x < 0;
    bool isAtNotch = hasNotch && !isOnRim && -alongSide > -getUnitsAcrossPixel(towardEnd * mirror, acrossPixelX, acrossPixelY);
    if (hasNotch && !isOnRim)
    {
        pixelsToOtherHalf = farAway;
    }

    Outline outline;
    outline.length = 2 * halfLength;
    outline.pixelsPastNearest = -min(pixelsToSeam, pixelsToOtherHalf);
    outline.nearest = straight;
    outline.other = rim;
    if (isOnRim)
    {
        outline.nearest = rim;
        outline.other = straight;
    }

    float otherSide = side;
    if (pixelsToOtherHalf < pixelsToSeam)
    {
        outline.other = outline.nearest;
        outline.other.direction.x = -outline.other.direction.x;
        otherSide = -side;
    }

    outline.nearest.along = halfLength + side * outline.nearest.along;
    if (isAtNotch)
    {
        float pastOtherSide = -dot(position * float2(1, -1), towardEnd);
        outline.nearest.along = 0;
        outline.nearest.pastNotch = side > 0 ? float2(-alongSide, pastOtherSide) : float2(pastOtherSide, -alongSide);
    }

    outline.other.along = halfLength + otherSide * outline.other.along;
    return outline;
}

Outline getOutline(Rasterized rasterized, Shape shape, Edge edge, float2 acrossPixelX, float2 acrossPixelY)
{
    switch (rasterized.kind)
    {
        case ellipseKind:
            return getOutlineOfEllipse(rasterized, edge, acrossPixelX, acrossPixelY);
        case flatArcKind:
            return getOutlineOfPie(rasterized, acrossPixelX, acrossPixelY);
        default:
            return getOutlineOfSides(rasterized, shape, acrossPixelX, acrossPixelY);
    }
}

float getDepthInBorder(Rasterized rasterized, float2 outward, float2 acrossPixelX, float2 acrossPixelY)
{
    return rasterized.borderWidth / 2 * (rasterized.widthUnit == pixelsUnit ? getUnitsAcrossPixel(outward, acrossPixelX, acrossPixelY) : 1);
}

float getLengthCutByCorner(Rasterized rasterized, float2 direction, float2 alongCorner, float tangentOfHalfTurn, float depth, float2 acrossPixelX, float2 acrossPixelY)
{
    if (tangentOfHalfTurn <= 0)
    {
        return 0;
    }

    float2 otherDirection = 2 * dot(direction, alongCorner) * alongCorner - direction;
    float otherDepth = getDepthInBorder(rasterized, float2(otherDirection.y, -otherDirection.x), acrossPixelX, acrossPixelY);
    float sine = abs(direction.x * otherDirection.y - direction.y * otherDirection.x);
    return max(depth * tangentOfHalfTurn + (otherDepth - depth) / max(sine, smallestSlant), 0);
}

float2 getInwardNearNotch(float2 inward, float2 inwardAtNotch, float fromNotch, float depth, bool isDot, float2 acrossPixelX, float2 acrossPixelY)
{
    float reach = isDot ? depth : getUnitsAcrossPixel(float2(inward.y, -inward.x), acrossPixelX, acrossPixelY);
    return normalize(lerp(inwardAtNotch, inward, saturate(fromNotch / reach)));
}

float2 getMiddleInsideCuts(Rasterized rasterized, Shape shape, float2 middle, float2 acrossPixelX, float2 acrossPixelY)
{
    for (int index = 0; index < 8; index++)
    {
        int corner = (index * 2 + (index < 4 ? 0 : 1)) & 7;
        float2 start = getOutlineCorner(rasterized, shape, corner).position;
        float2 direction = normalize(getOutlineCorner(rasterized, shape, corner + 1).position - start);
        float2 inward = float2(-direction.y, direction.x);
        float depth = getDepthInBorder(rasterized, inward, acrossPixelX, acrossPixelY);
        middle += inward * max(depth - dot(middle - start, inward), 0);
    }

    return middle;
}

float2 getMiddleOfSidesBorder(Rasterized rasterized, Shape shape, float along, bool isDot, float2 acrossPixelX, float2 acrossPixelY)
{
    int count = getOutlineSideCount(rasterized);
    int index = 0;
    OutlineSide side = getOutlineSide(rasterized, shape, 0);
    if (rasterized.kind == starKind)
    {
        index = clamp(int(floor(along / side.length)), 0, count - 1);
        along -= index * side.length;
        side = getOutlineSide(rasterized, shape, index);
    }

    while (along > side.length && index < count - 1)
    {
        along -= side.length;
        index++;
        side = getOutlineSide(rasterized, shape, index);
    }

    float2 lengthsOfCorners = side.radii * side.halfTurns;
    float2 inward = float2(-side.direction.y, side.direction.x);
    float fromStraightStart = along - lengthsOfCorners.x;
    float pastStraightEnd = fromStraightStart - (side.straight.y - side.straight.x);
    bool isAtEnd = pastStraightEnd > 0;
    float radius = isAtEnd ? side.radii.y : side.radii.x;
    bool isOnCorner = radius > 0 && (isAtEnd || fromStraightStart < 0);
    float angle = isOnCorner ? (isAtEnd ? pastStraightEnd : fromStraightStart) / radius : 0;
    float2 outward = side.direction * sin(angle) - inward * cos(angle);
    float depth = getDepthInBorder(rasterized, outward, acrossPixelX, acrossPixelY);
    float2 onOutline;
    if (isOnCorner && radius > depth)
    {
        onOutline = side.start + side.direction * (isAtEnd ? side.straight.y : side.straight.x) + inward * radius + outward * radius;
        inward = -outward;
    }
    else
    {
        float2 cutByCorners;
        cutByCorners.x = getLengthCutByCorner(rasterized, side.direction, side.alongStartCorner, side.tangentsOfHalfTurns.x, depth, acrossPixelX, acrossPixelY);
        cutByCorners.y = getLengthCutByCorner(rasterized, side.direction, side.alongEndCorner, side.tangentsOfHalfTurns.y, depth, acrossPixelX, acrossPixelY);
        float alongSide = side.straight.x + fromStraightStart;
        alongSide = min(max(alongSide, cutByCorners.x), max(side.sideLength - cutByCorners.y, cutByCorners.x));
        onOutline = side.start + side.direction * alongSide;
    }

    if (any(side.tangentsOfHalfTurns <= 0))
    {
        bool isNotchAtEnd = side.tangentsOfHalfTurns.y <= 0;
        float2 alongNotch = isNotchAtEnd ? side.alongEndCorner : side.alongStartCorner;
        float fromNotch = isNotchAtEnd ? side.length - along : along;
        inward = getInwardNearNotch(inward, float2(-alongNotch.y, alongNotch.x), fromNotch, depth, isDot, acrossPixelX, acrossPixelY);
    }

    float2 middle = onOutline + inward * depth;
    return rasterized.kind == rectangleChamferedKind ? getMiddleInsideCuts(rasterized, shape, middle, acrossPixelX, acrossPixelY) : middle;
}

float2 getMiddleOfEllipseBorder(Rasterized rasterized, float along, float2 acrossPixelX, float2 acrossPixelY)
{
    bool isTall = rasterized.halfSize.y > rasterized.halfSize.x;
    float2 radii = isTall ? rasterized.halfSize.yx : rasterized.halfSize;
    float quarterLength = getEllipseLength(radii, pi / 2);
    int quarter = clamp(int(floor(along / quarterLength)), 0, 3);
    along -= quarter * quarterLength;
    float fromRight = (quarter & 1) != 0 ? quarterLength - along : along;
    float angle = getEllipseAngle(radii, isTall ? quarterLength - fromRight : fromRight, quarterLength);
    float2 direction = float2(cos(angle), sin(angle));
    float2 outward = normalize(direction / radii);
    float2 onOutline = direction * radii;
    onOutline = isTall ? onOutline.yx : onOutline;
    outward = isTall ? outward.yx : outward;
    float2 quadrant = float2(quarter == 1 || quarter == 2 ? -1 : 1, quarter >= 2 ? -1 : 1);
    float depth = getDepthInBorder(rasterized, outward * quadrant, acrossPixelX, acrossPixelY);
    return max(onOutline - outward * depth, 0) * quadrant;
}

float2 getMiddleOfPieBorder(Rasterized rasterized, float along, bool isDot, float2 acrossPixelX, float2 acrossPixelY)
{
    float radius = rasterized.halfSize.x;
    float2 towardEnd = rasterized.kindValues.zw;
    float halfAngle = atan2(towardEnd.y, towardEnd.x);
    float rimLength = halfAngle * radius;
    float fromMiddle = along - rimLength - radius;
    float2 side = float2(1, fromMiddle < 0 ? -1 : 1);
    fromMiddle = abs(fromMiddle);
    if (fromMiddle < rimLength)
    {
        float angle = fromMiddle / radius;
        float depth = getDepthInBorder(rasterized, float2(cos(angle), sin(angle)) * side, acrossPixelX, acrossPixelY);
        float rimRadius = max(radius - depth, 0);
        float largestAngle = halfAngle - asin(min(depth / max(rimRadius, smallest), 1));
        angle = max(min(angle, largestAngle), 0);
        return float2(cos(angle), sin(angle)) * rimRadius * side;
    }

    float2 outward = float2(-towardEnd.y, towardEnd.x);
    float depth = getDepthInBorder(rasterized, outward * side, acrossPixelX, acrossPixelY);
    float rimRadius = max(radius - depth, depth);
    float nearest = towardEnd.x > 0 ? depth * towardEnd.x / max(towardEnd.y, smallest) : 0;
    float farthest = sqrt(rimRadius * rimRadius - depth * depth);
    float alongSide = min(max(radius + rimLength - fromMiddle, nearest), farthest);
    float2 inward = -outward;
    if (towardEnd.x < 0)
    {
        inward = getInwardNearNotch(inward, float2(1, 0), alongSide, depth, isDot, acrossPixelX, acrossPixelY);
    }

    return (towardEnd * alongSide + inward * depth) * side;
}

float getPixelsPastRoundEnd(Rasterized rasterized, Shape shape, PathDash dash, float along, PathSpace pixelSpace, float2 acrossPixelX, float2 acrossPixelY)
{
    along -= floor(along / dash.pathLength) * dash.pathLength;
    bool isDot = dash.length == 0;
    float2 middle;
    switch (rasterized.kind)
    {
        case ellipseKind:
            middle = getMiddleOfEllipseBorder(rasterized, along, acrossPixelX, acrossPixelY);
            break;
        case flatArcKind:
            middle = getMiddleOfPieBorder(rasterized, along, isDot, acrossPixelX, acrossPixelY);
            break;
        default:
            middle = getMiddleOfSidesBorder(rasterized, shape, along, isDot, acrossPixelX, acrossPixelY);
            break;
    }

    return getPixelsPastCircle(rasterized.fromCenter - middle, rasterized.borderWidth / 2, rasterized.widthUnit == pixelsUnit, pixelSpace, acrossPixelX, acrossPixelY);
}

float getPixelsPastRoundEnds(Rasterized rasterized, Shape shape, PathDash dash, float along, PathSpace pixelSpace, float2 acrossPixelX, float2 acrossPixelY)
{
    DashPlace place = getDashPlace(dash, along);
    bool isNearStart = place.isInDash && along - place.start < place.end - along;
    float distance = getPixelsPastRoundEnd(rasterized, shape, dash, isNearStart ? place.start : place.end, pixelSpace, acrossPixelX, acrossPixelY);
    if (!place.isInDash)
    {
        distance = min(distance, getPixelsPastRoundEnd(rasterized, shape, dash, place.nextStart, pixelSpace, acrossPixelX, acrossPixelY));
    }

    return distance;
}

float getBorderDashCoverageAt(Rasterized rasterized, PathDash dash, OutlinePlace outlinePlace, float pastRoundEnds, float solidCoverage, float2 acrossPixelX, float2 acrossPixelY)
{
    DashPlace place = getDashPlace(dash, outlinePlace.along);
    float pixelsPerLength = max(outlinePlace.scale, smallest) / getUnitsAcrossPixel(outlinePlace.direction, acrossPixelX, acrossPixelY);
    float2 pastNotch = outlinePlace.pastNotch;
    float pastDash = min(place.along - place.end + pastNotch.x, place.nextStart - place.along + pastNotch.y);
    if (place.isInDash)
    {
        bool isRoundAtNotch = !dash.isFlat && any(pastNotch != 0);
        bool startsAtNotch = isRoundAtNotch && (place.along - place.start) * pixelsPerLength < 1;
        bool endsAtNotch = isRoundAtNotch && (place.end - place.along) * pixelsPerLength < 1;
        float pastStart = place.start - place.along + (startsAtNotch ? pastNotch.y : -pastNotch.x);
        float pastEnd = place.along - place.end + (endsAtNotch ? pastNotch.x : -pastNotch.y);
        pastDash = max(pastStart, pastEnd);
    }

    float distance = min(dash.length > 0 ? pastDash * pixelsPerLength : farAway, pastRoundEnds);
    float2 outward = float2(outlinePlace.direction.y, -outlinePlace.direction.x);
    float roundLength = dash.isFlat ? 0 : getDepthInBorder(rasterized, outward, acrossPixelX, acrossPixelY) * pi / 2;
    return getDashCoverage(clamp(0.5 - distance, 0, solidCoverage), solidCoverage, (dash.length + roundLength) * pixelsPerLength, (dash.period - dash.length) * pixelsPerLength, dash.period * pixelsPerLength);
}

float getBorderDashCoverage(Rasterized rasterized, Edge edge, float borderPixels, float solidCoverage, float2 acrossPixelX, float2 acrossPixelY)
{
    Shape shape = drawing.shapes[rasterized.shapeIndex];
    PathSpace pixelSpace = createPixelSpace(acrossPixelX, acrossPixelY);
    Outline outline = getOutline(rasterized, shape, edge, acrossPixelX, acrossPixelY);
    PathDash dash = getPathDash(drawing.dashes[rasterized.shapeIndex], uint(shape.variant), outline.length);
    float pastRoundEnds = farAway;
    if (!dash.isFlat)
    {
        pastRoundEnds = getPixelsPastRoundEnds(rasterized, shape, dash, outline.nearest.along, pixelSpace, acrossPixelX, acrossPixelY);
        if (outline.pixelsPastNearest > -borderPixels)
        {
            pastRoundEnds = min(pastRoundEnds, getPixelsPastRoundEnds(rasterized, shape, dash, outline.other.along, pixelSpace, acrossPixelX, acrossPixelY));
        }
    }

    float shareOfNearest = saturate(0.5 - outline.pixelsPastNearest);
    float coverage = shareOfNearest * getBorderDashCoverageAt(rasterized, dash, outline.nearest, pastRoundEnds, solidCoverage, acrossPixelX, acrossPixelY);
    if (shareOfNearest < 1)
    {
        coverage += (1 - shareOfNearest) * getBorderDashCoverageAt(rasterized, dash, outline.other, pastRoundEnds, solidCoverage, acrossPixelX, acrossPixelY);
    }

    return coverage;
}

float4 getDashedArcColor(Rasterized rasterized, float solidDistance, float unitsPerPixel, float mostCoverage, float2 acrossPixelX, float2 acrossPixelY)
{
    Shape shape = drawing.shapes[rasterized.shapeIndex];
    float radius = rasterized.kindValues.x;
    float halfAngle = atan2(rasterized.kindValues.w, rasterized.kindValues.z);
    float centerToPosition = length(rasterized.fromCenter);
    float2 outward = centerToPosition > 0 ? rasterized.fromCenter / centerToPosition : float2(1, 0);
    float pathLength = 2 * halfAngle * radius;
    float along = (atan2(outward.y, outward.x) + halfAngle) * radius;
    PathDash dash = getPathDash(drawing.dashes[rasterized.shapeIndex], uint(shape.variant), pathLength);
    DashPlace place = getDashPlace(dash, clamp(along, 0, pathLength));
    float2 direction = float2(-outward.y, outward.x);
    float unitsAlongPixel = getUnitsAcrossPixel(direction, acrossPixelX, acrossPixelY);
    float pixelsPerLength = max(centerToPosition / radius, smallest) / unitsAlongPixel;
    bool isInPixels = rasterized.widthUnit == pixelsUnit;
    float halfWidth = isInPixels ? rasterized.outsetPixels : rasterized.kindValues.y;
    float dashDistance = place.isInDash ? -farAway : farAway;
    float dashUnitsPerPixel = unitsAlongPixel;
    if (dash.isFlat)
    {
        float pastStart = place.hasStart ? place.start - along : -farAway;
        float pastEnd = place.hasEnd ? along - place.end : -farAway;
        float beforeNext = place.hasNext ? place.nextStart - along : farAway;
        float pastDash = place.isInDash ? max(pastStart, pastEnd) : min(place.hasEnd ? pastEnd : farAway, beforeNext);
        dashDistance = pastDash * pixelsPerLength;
    }

    bool isOppositeTheStart = along > pathLength / 2;
    float oppositeEnd = isOppositeTheStart ? 0 : pathLength;
    DashPlace opposite = getDashPlace(dash, isOppositeTheStart ? 0 : pathLength + dash.tolerance);
    float oppositeDash = opposite.isInDash ? oppositeEnd : isOppositeTheStart ? opposite.nextStart : opposite.end;
    bool hasOpposite = dash.hasEnds && rasterized.kind == roundArcKind && (opposite.isInDash || !dash.isFlat);
    bool isInRoundGap = !dash.isFlat && !place.isInDash;
    float3 roundEnds = float3(place.end, place.nextStart, oppositeDash) / radius - halfAngle;
    bool3 hasRoundEnds = bool3(isInRoundGap && place.hasEnd, isInRoundGap && place.hasNext, hasOpposite);
    PathSpace pixelSpace = createPixelSpace(acrossPixelX, acrossPixelY);
    for (uint index = 0; index < 3; index++)
    {
        if (!hasRoundEnds[index])
        {
            continue;
        }

        float2 toPosition = rasterized.fromCenter - float2(cos(roundEnds[index]), sin(roundEnds[index])) * radius;
        float distance = getPixelsPastCircle(toPosition, halfWidth, isInPixels, pixelSpace, acrossPixelX, acrossPixelY);
        if (distance < dashDistance)
        {
            dashDistance = distance;
            dashUnitsPerPixel = any(toPosition != 0) ? getUnitsAcrossPixel(normalize(toPosition), acrossPixelX, acrossPixelY) : unitsAlongPixel;
        }
    }

    float roundLength = dash.isFlat ? 0 : halfWidth * (isInPixels ? unitsPerPixel : 1) * pi / 2;
    float solidCoverage = clamp(0.5 - solidDistance, 0, mostCoverage);
    float periodPixels = dash.period * pixelsPerLength;
    float sharpness = getSharpness(periodPixels);
    float coverage = getDashCoverage(clamp(0.5 - max(solidDistance, dashDistance), 0, mostCoverage), solidCoverage, (dash.length + roundLength) * pixelsPerLength, (dash.period - dash.length) * pixelsPerLength, periodPixels);
    bool isBorderOnDash = !isInPixels ? dashDistance + rasterized.borderWidth / dashUnitsPerPixel > solidDistance + rasterized.borderWidth / unitsPerPixel : dashDistance > solidDistance;
    float borderDistance = lerp(solidDistance, isBorderOnDash ? dashDistance : solidDistance, sharpness);
    float borderUnitsPerPixel = lerp(unitsPerPixel, isBorderOnDash ? dashUnitsPerPixel : unitsPerPixel, sharpness);
    return getBorderedColor(rasterized, getBorderShare(rasterized, borderDistance, borderUnitsPerPixel), coverage);
}

float4 getDashedColor(Rasterized rasterized, Edge edge, float distance, float unitsPerPixel, float mostCoverage, float2 acrossPixelX, float2 acrossPixelY)
{
    if ((drawing.shapes[rasterized.shapeIndex].variant & hasDashesOnBorder) == 0)
    {
        return getDashedArcColor(rasterized, distance, unitsPerPixel, mostCoverage, acrossPixelX, acrossPixelY);
    }

    float coverage = clamp(0.5 - distance, 0, mostCoverage);
    float border = getBorderShare(rasterized, distance, unitsPerPixel);
    if (coverage > 0 && border > 0)
    {
        border = getBorderDashCoverage(rasterized, edge, getBorderPixels(rasterized, unitsPerPixel), border * coverage, acrossPixelX, acrossPixelY) / coverage;
    }

    return getBorderedColor(rasterized, border, coverage);
}

float3 ditherPremultiplied(float3 drawn, float largest, float2 pixel)
{
    float noise = frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715)))) - 0.5;
    float3 linearPerSrgb = drawing.convertsToLinear != 0 ? max(2.275 * pow(drawn, 1.4 / 2.4), 1 / 12.92) : 1;
    return drawn + noise * linearPerSrgb * min(largest, colorStep);
}

float4 dither(float4 color, float2 pixel)
{
    float3 dithered = ditherPremultiplied(color.rgb * color.a, color.a, pixel);
    float brightest = max(dithered.r, max(dithered.g, dithered.b));
    float opacity = saturate(max(color.a, brightest) + max(-brightest, 0));
    return float4(saturate(dithered / max(opacity, smallest)), opacity);
}

float4 getColor(Rasterized rasterized, bool isForUi, bool hasGradients, bool isDashed)
{
    float2 acrossPixelX = ddx(rasterized.fromCenter);
    float2 acrossPixelY = ddy(rasterized.fromCenter);
    if (hasGradients)
    {
        setGradientColors(rasterized, false, acrossPixelX, acrossPixelY);
    }

    if (!isForUi)
    {
        acrossPixelX *= rasterized.edgePixels;
        acrossPixelY *= rasterized.edgePixels;
    }

    float mostUnitsPerPixel = length(float4(acrossPixelX, acrossPixelY));
    if (rasterized.kind == rectangleKind && isAwayFromEdges(rasterized, mostUnitsPerPixel, 0))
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
    float halfThickness = min(rasterized.halfSize.x, rasterized.halfSize.y);
    if (!isForUi && rasterized.kind >= ellipseKind)
    {
        edge = getEdgeOfKind(rasterized, acrossPixelX, acrossPixelY);
        halfThickness = drawing.shapes[rasterized.shapeIndex].halfThickness;
    }

    float unitsPerPixel = getUnitsAcrossPixel(edge.outward, acrossPixelX, acrossPixelY);
    float outsetPixels = !isForUi && rasterized.kind == flatArcKind ? 0 : rasterized.outsetPixels;
    float distance = edge.distance / unitsPerPixel - outsetPixels;
    float halfThicknessPixels = halfThickness / unitsPerPixel + rasterized.outsetPixels;
    if (!isForUi && rasterized.kind == flatArcKind)
    {
        float halfWidthPixels = rasterized.kindValues.y / unitsPerPixel + rasterized.outsetPixels;
        halfThicknessPixels = min(halfWidthPixels, halfThickness / unitsPerPixel);
    }

    float mostCoverage = saturate(2 * halfThicknessPixels);
    if (isDashed)
    {
        return getDashedColor(rasterized, edge, distance, unitsPerPixel, mostCoverage, acrossPixelX, acrossPixelY);
    }

    float coverage = clamp(0.5 - distance, 0, mostCoverage);

    if (rasterized.kind == colorSquareKind || rasterized.kind == hueStripKind)
    {
        return float4(getGradientColor(rasterized), coverage);
    }

    return getBorderedColor(rasterized, getBorderShare(rasterized, distance, unitsPerPixel), coverage);
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return getColor(rasterized, false, false, false);
}

[shader("fragment")]
float4 gradientFragmentMain(Rasterized rasterized) : SV_Target
{
    return dither(getColor(rasterized, false, true, false), rasterized.position.xy);
}

float4 getDitheredDashedColor(Rasterized rasterized)
{
    float4 color = getColor(rasterized, false, true, true);
    return any(rasterized.gradientIndices != 0) ? dither(color, rasterized.position.xy) : color;
}

[shader("fragment")]
float4 dashedFragmentMain(Rasterized rasterized) : SV_Target
{
    return getDitheredDashedColor(rasterized);
}

[shader("fragment")]
float4 uiFragmentMain(Rasterized rasterized) : SV_Target
{
    return getColor(rasterized, true, false, false);
}

[shader("vertex")]
Rasterized blurredVertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    uint shapeIndex = drawing.firstShape + instanceIndex;
    Shape shape = drawing.shapes[shapeIndex];
    ShapeAxes axes = getShapeAxes(shape);
    float2 corner = corners[vertexIndex];
    float2 fromCenter = corner * (shape.halfSize + shape.deviation * deviationsInBlur);
    float4 shapeCorner = axes.center + axes.right * fromCenter.x + axes.up * fromCenter.y;
    fromCenter += corner * getUnitsPerPixel(shapeCorner, axes.right, axes.up, smallestSlant) * (shape.outsetPixels + fadePixels);
    return rasterize(shape, shapeIndex, axes, fromCenter);
}

float getHalfWidthOfEllipse(float2 radii, float inset, float y)
{
    float2 squares = radii * radii;
    float2 insets = inset * radii.yx;
    float sine = min(abs(y) / radii.y, 1);
    for (uint step = 0; inset > 0 && step < insetEllipseSteps; step++)
    {
        float normalLength = sqrt(lerp(squares.y, squares.x, sine * sine));
        float height = sine * (radii.y - insets.y / normalLength);
        float heightPerSine = radii.y - insets.y * squares.y / (normalLength * normalLength * normalLength);
        sine = clamp(sine + (abs(y) - height) / max(heightPerSine, smallest), 0, 1);
    }

    return sqrt(1 - sine * sine) * max(radii.x - insets.x / sqrt(lerp(squares.y, squares.x, sine * sine)), 0);
}

float2 getInsetsOfRow(BlurredOutline outline, float y)
{
    float4 sizes = outline.cornerSizes;
    float halfHeight = outline.halfSize.y;
    if (outline.kind == ellipseKind)
    {
        return outline.halfSize.x - getHalfWidthOfEllipse(outline.radii, outline.ellipseInset, y);
    }

    if (outline.kind == rectangleChamferedKind)
    {
        float2 pastBottomCuts = sizes.xy - halfHeight - y;
        float2 pastTopCuts = sizes.wz - halfHeight + y;
        return max(max(pastBottomCuts, pastTopCuts), 0);
    }

    float2 radii = y < 0 ? sizes.xy : sizes.wz;
    float2 widths = max(radii - outline.cornerInset.x, 0);
    float2 heights = max(radii - outline.cornerInset.y, 0);
    float2 shares = saturate((abs(y) - halfHeight + heights) / max(heights, smallest));
    return widths * (1 - sqrt(1 - shares * shares));
}

float getBlurredShareOfRow(BlurredOutline outline, float2 fromCenter, float y, float deviation)
{
    float2 insets = getInsetsOfRow(outline, y);
    float left = insets.x - outline.halfSize.x;
    float right = max(outline.halfSize.x - insets.y, left);
    float2 shareBelow = getBellCurveShareBelow((fromCenter.x - float2(left, right)) / deviation);
    return shareBelow.x - shareBelow.y;
}

float getBlurredCoverage(BlurredOutline outline, float2 fromCenter, float2 deviations)
{
    float2 toSides = abs(fromCenter) - outline.halfSize;
    if (outline.kind == ellipseKind)
    {
        toSides = abs(fromCenter) * outline.radii.yx * outline.radii.yx;
    }

    if (toSides.y > toSides.x)
    {
        outline.halfSize = outline.halfSize.yx;
        outline.radii = outline.radii.yx;
        outline.cornerSizes = outline.cornerSizes.xwzy;
        outline.cornerInset = outline.cornerInset.yx;
        fromCenter = fromCenter.yx;
        deviations = deviations.yx;
    }

    float reach = deviations.y * deviationsInBlur;
    float bottom = max(fromCenter.y - reach, -outline.halfSize.y);
    float top = min(fromCenter.y + reach, outline.halfSize.y);
    if (bottom >= top)
    {
        return 0;
    }

    float middle = (bottom + top) / 2;
    float halfHeight = (top - bottom) / 2;
    float sum = 0;
    for (uint index = 0; index < 8; index++)
    {
        float side = index < 4 ? -1 : 1;
        float y = middle + side * halfHeight * quadraturePositions[index & 3];
        float fromPixel = (y - fromCenter.y) / deviations.y;
        sum += quadratureWeights[index & 3] * exp(-fromPixel * fromPixel / 2) * getBlurredShareOfRow(outline, fromCenter, y, deviations.x);
    }

    return sum * halfHeight / (deviations.y * sqrt(2 * pi));
}

float4 getBlurredColor(Rasterized rasterized)
{
    float2 acrossPixelX = ddx(rasterized.fromCenter);
    float2 acrossPixelY = ddy(rasterized.fromCenter);
    setGradientColors(rasterized, false, acrossPixelX, acrossPixelY);
    float mostUnitsPerPixel = length(float4(acrossPixelX, acrossPixelY));
    if (rasterized.kind == rectangleKind && isAwayFromEdges(rasterized, mostUnitsPerPixel, rasterized.deviation * deviationsInBlur))
    {
        return rasterized.color;
    }

    float2 unitsPerPixel = float2(getUnitsAcrossPixel(float2(1, 0), acrossPixelX, acrossPixelY), getUnitsAcrossPixel(float2(0, 1), acrossPixelX, acrossPixelY));
    float2 pixelDeviations = unitsPerPixel * pixelDeviation;
    float2 deviations = sqrt(rasterized.deviation * rasterized.deviation + pixelDeviations * pixelDeviations);
    float2 fromCenter = rasterized.fromCenter;
    float2 outset = rasterized.outsetPixels * unitsPerPixel;
    float2 border = rasterized.widthUnit == pixelsUnit ? rasterized.borderWidth * unitsPerPixel : rasterized.borderWidth;
    bool isChamfered = rasterized.kind == rectangleChamferedKind;
    BlurredOutline outline;
    outline.kind = rasterized.kind;
    outline.halfSize = rasterized.halfSize + outset;
    outline.cornerSizes = isChamfered ? rasterized.kindValues : rasterized.cornerRadii;
    outline.cornerInset = -outset;
    outline.ellipseInset = 0;
    if (rasterized.kind == ellipseKind && rasterized.widthUnit == pixelsUnit)
    {
        fromCenter /= unitsPerPixel;
        deviations /= unitsPerPixel;
        outline.halfSize /= unitsPerPixel;
        border = rasterized.borderWidth;
    }

    outline.radii = outline.halfSize;
    float coverage = getBlurredCoverage(outline, fromCenter, deviations);
    float borderShare = 0;
    if (rasterized.borderWidth > 0 && coverage > 0)
    {
        outline.halfSize = max(outline.halfSize - border, 0);
        outline.cornerSizes = isChamfered ? max(outline.cornerSizes - (border.x + border.y - length(border)), 0) : outline.cornerSizes;
        outline.cornerInset = border;
        outline.ellipseInset = border.x;
        borderShare = saturate(1 - getBlurredCoverage(outline, fromCenter, deviations) / coverage);
    }

    return getBorderedColor(rasterized, borderShare, saturate(coverage));
}

[shader("fragment")]
float4 blurredFragmentMain(Rasterized rasterized) : SV_Target
{
    return dither(getBlurredColor(rasterized), rasterized.position.xy);
}

Rasterized getPathVertex(uint vertexIndex, uint instanceIndex, bool isTapered)
{
    uint shapeIndex = drawing.firstShape + instanceIndex;
    Shape shape = drawing.shapes[shapeIndex];
    ShapeAxes axes = getShapeAxes(shape);
    PathSegment segment = getPathSegment(shape, isTapered);
    bool isInPixels = getWidthUnit(shape) == pixelsUnit;
    PathJoint startJoint = getPathJoint(segment, false, axes, isInPixels);
    PathJoint endJoint = getPathJoint(segment, true, axes, isInPixels);
    float2 corner = corners[vertexIndex];
    PathJoint joint = startJoint;
    if (corner.x > 0)
    {
        joint = endJoint;
    }

    float2 fromCenter = getQuadCorner(segment, joint, isInPixels, corner, axes);
    int2 behind = getPathNeighbors(shapeIndex, segment, startJoint, false);
    int2 ahead = getPathNeighbors(shapeIndex, segment, endJoint, true);
    if (behind.y + ahead.y > 0)
    {
        behind = startJoint.isCut && behind.y == 0 ? int2(segment.toPrevious, 1) : behind;
        ahead = endJoint.isCut && ahead.y == 0 ? int2(segment.toNext, 1) : ahead;
    }

    Rasterized rasterized = rasterize(shape, shapeIndex, axes, fromCenter);
    rasterized.halfSize = float2(behind.x, behind.y + 1 + ahead.y);
    rasterized.kindValues.xy = float2(startJoint.isCut ? segment.toPrevious : 0, endJoint.isCut ? segment.toNext : 0);
    return rasterized;
}

float4 getPathColor(Rasterized rasterized, bool isTapered, bool isDashed)
{
    float2 acrossPixelX = ddx(rasterized.fromCenter);
    float2 acrossPixelY = ddy(rasterized.fromCenter);
    PathCoverage path = getPathCoverage(rasterized, isTapered, isDashed);
    if (!path.isDrawnByThis)
    {
        return 0;
    }

    setGradientColors(rasterized, true, acrossPixelX, acrossPixelY);
    float mostCoverage = saturate(2 * path.halfWidth / path.unitsPerPixel);
    float distance = path.distance;
    float borderUnitsPerPixel = path.unitsPerPixel;
    float coverage = clamp(0.5 - distance, 0, mostCoverage);
    if (isDashed)
    {
        float solidCoverage = clamp(0.5 - path.solidDistance, 0, mostCoverage);
        float sharpness = getSharpness(path.periodPixels);
        coverage = getDashCoverage(coverage, solidCoverage, path.dashPixels, path.gapPixels, path.periodPixels);
        distance = lerp(path.solidDistance, path.borderDistance, sharpness);
        borderUnitsPerPixel = lerp(path.unitsPerPixel, path.borderUnitsPerPixel, sharpness);
    }

    float4 color = getBorderedColor(rasterized, getBorderShare(rasterized, distance, borderUnitsPerPixel), coverage);
    return any(rasterized.gradientIndices != 0) ? dither(color, rasterized.position.xy) : color;
}

[shader("vertex")]
Rasterized pathVertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    return getPathVertex(vertexIndex, instanceIndex, false);
}

[shader("fragment")]
float4 pathFragmentMain(Rasterized rasterized) : SV_Target
{
    return getPathColor(rasterized, false, false);
}

[shader("vertex")]
Rasterized taperedPathVertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    return getPathVertex(vertexIndex, instanceIndex, true);
}

[shader("fragment")]
float4 taperedPathFragmentMain(Rasterized rasterized) : SV_Target
{
    return getPathColor(rasterized, true, false);
}

[shader("fragment")]
float4 dashedPathFragmentMain(Rasterized rasterized) : SV_Target
{
    return getPathColor(rasterized, true, true);
}

float getClipCoverage(ShapeClip clip, float3 position, float3 acrossPixelX, float3 acrossPixelY)
{
    float depth = dot(clip.toDepth.xyz, position);
    if (depth <= 0)
    {
        return 0;
    }

    float2 fromCenter = float2(dot(clip.toRight.xyz, position), dot(clip.toUp.xyz, position)) / depth;
    float2 clipAcrossPixelX = (float2(dot(clip.toRight.xyz, acrossPixelX), dot(clip.toUp.xyz, acrossPixelX)) - fromCenter * dot(clip.toDepth.xyz, acrossPixelX)) / depth;
    float2 clipAcrossPixelY = (float2(dot(clip.toRight.xyz, acrossPixelY), dot(clip.toUp.xyz, acrossPixelY)) - fromCenter * dot(clip.toDepth.xyz, acrossPixelY)) / depth;
    Edge edge = getEdge(fromCenter, clip.halfSize, clip.cornerRadii);
    float unitsPerPixel = getUnitsAcrossPixel(edge.outward, clipAcrossPixelX, clipAcrossPixelY) * getEdgePixels(clip.edgePixels);
    float mostCoverage = saturate(2 * min(clip.halfSize.x, clip.halfSize.y) / unitsPerPixel);
    return clamp(0.5 - edge.distance / unitsPerPixel, 0, mostCoverage);
}

float getDrawnClipCoverage(ShapeClip clip, float2 pixel)
{
    if (any(pixel < clip.drawnMinimum) || any(pixel >= clip.drawnMaximum))
    {
        return 0;
    }

    return drawing.clipTexture.Load(int3(int2(floor(pixel - clip.drawnMinimum + clip.positionInTexture)), 0)).a;
}

float getCoverageOfClips(Shape shape, float2 positionInImage)
{
    float2 share = float2(0.5 + 0.5 * positionInImage.x, 0.5 - 0.5 * positionInImage.y);
    float2 pixel = share * drawing.imageSize / drawing.layerToImage.xy;
    float3 position = float3(positionInImage, 1);
    float2 acrossPixel = 2 * drawing.layerToImage.xy / drawing.imageSize;
    float3 positionAcrossPixelX = float3(acrossPixel.x, 0, 0);
    float3 positionAcrossPixelY = float3(0, acrossPixel.y, 0);
    float coverage = 1;
    for (uint index = uint(shape.variant) >> clipIndexShift; index != 0 && coverage > 0; index = drawing.clips[index].outerIndex)
    {
        ShapeClip clip = drawing.clips[index];
        float inside = clip.isDrawn != 0
            ? getDrawnClipCoverage(clip, pixel)
            : getClipCoverage(clip, position, positionAcrossPixelX, positionAcrossPixelY);
        coverage = min(coverage, clip.isInverted != 0 ? 1 - inside : inside);
    }

    return coverage;
}

float4 applyClips(float4 color, Rasterized rasterized)
{
    Shape shape = drawing.shapes[rasterized.shapeIndex];
    float4 position = getPositionOnPlane(getShapeAxes(shape), rasterized.fromCenter);
    float2 positionInImage = position.xy / position.w * drawing.layerToImage.xy + drawing.layerToImage.zw;
    return float4(color.rgb, color.a * getCoverageOfClips(shape, positionInImage));
}

[shader("fragment")]
float4 clippedFragmentMain(Rasterized rasterized) : SV_Target
{
    return applyClips(getColor(rasterized, false, false, false), rasterized);
}

[shader("fragment")]
float4 clippedGradientFragmentMain(Rasterized rasterized) : SV_Target
{
    return applyClips(dither(getColor(rasterized, false, true, false), rasterized.position.xy), rasterized);
}

[shader("fragment")]
float4 clippedDashedFragmentMain(Rasterized rasterized) : SV_Target
{
    return applyClips(getDitheredDashedColor(rasterized), rasterized);
}

[shader("fragment")]
float4 clippedBlurredFragmentMain(Rasterized rasterized) : SV_Target
{
    return applyClips(dither(getBlurredColor(rasterized), rasterized.position.xy), rasterized);
}

[shader("fragment")]
float4 clippedPathFragmentMain(Rasterized rasterized) : SV_Target
{
    return applyClips(getPathColor(rasterized, false, false), rasterized);
}

[shader("fragment")]
float4 clippedTaperedPathFragmentMain(Rasterized rasterized) : SV_Target
{
    return applyClips(getPathColor(rasterized, true, false), rasterized);
}

[shader("fragment")]
float4 clippedDashedPathFragmentMain(Rasterized rasterized) : SV_Target
{
    return applyClips(getPathColor(rasterized, true, true), rasterized);
}

float2 getPositionInImage(float2 pixel)
{
    float2 share = pixel * drawing.layerToImage.xy / drawing.imageSize;
    return float2(2 * share.x - 1, 1 - 2 * share.y);
}

float4 getBlurredLayerColor(Shape shape, float2 texel)
{
    float2 size = ceil(2 * shape.halfSize / shape.kindValues.w);
    float2 inside = clamp(texel, 0.5, size - 0.5);
    float2 coordinate = (shape.kindValues.xy + inside) / shape.cornerRadii.xy;
    return shape.image.SampleLevel(drawing.sampling, coordinate, 0);
}

float4 getLayerColor(Shape shape, float2 pixel)
{
    float2 fromCorner = pixel - shape.center + shape.halfSize;
    bool isBlurred = shape.kindValues.w > 0;
    float4 drawn = isBlurred
        ? getBlurredLayerColor(shape, fromCorner / shape.kindValues.w)
        : shape.image.Load(int3(int2(floor(fromCorner + shape.kindValues.xy)), 0));
    float4 color = drawn * shape.kindValues.z;
    color.a = (shape.variant & isAddedLayer) != 0 ? 0 : color.a;
    if (!isBlurred)
    {
        return color;
    }

    float largest = max(color.a, max(color.r, max(color.g, color.b)));
    float3 dithered = ditherPremultiplied(color.rgb, largest, pixel);
    float brightest = max(dithered.r, max(dithered.g, dithered.b));
    return float4(max(dithered, 0), saturate(color.a + max(-brightest, 0)));
}

[shader("vertex")]
RasterizedLayer layerVertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    RasterizedLayer rasterized;
    rasterized.shapeIndex = drawing.firstShape + instanceIndex;
    Shape shape = drawing.shapes[rasterized.shapeIndex];
    rasterized.pixel = shape.center + corners[vertexIndex] * shape.halfSize;
    rasterized.position = float4((getPositionInImage(rasterized.pixel) - drawing.layerToImage.zw) / drawing.layerToImage.xy, 0, 1);
    return rasterized;
}

[shader("fragment")]
float4 layerFragmentMain(RasterizedLayer rasterized) : SV_Target
{
    return getLayerColor(drawing.shapes[rasterized.shapeIndex], rasterized.pixel);
}

[shader("fragment")]
float4 clippedLayerFragmentMain(RasterizedLayer rasterized) : SV_Target
{
    Shape shape = drawing.shapes[rasterized.shapeIndex];
    return getLayerColor(shape, rasterized.pixel) * getCoverageOfClips(shape, getPositionInImage(rasterized.pixel));
}
