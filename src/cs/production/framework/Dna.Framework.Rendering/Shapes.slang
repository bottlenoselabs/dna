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
    uint widthUnit;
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

struct ShapePlaneAxes
{
    float4 right;
    float4 up;
    float4 origin;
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
    GpuSpan<ShapePlaneAxes> planes;
    float4 worldToClipRow1;
    float4 worldToClipRow2;
    float4 worldToClipRow3;
    float4 worldToClipRow4;
    SamplerState.Handle sampling;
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
    nointerpolation float4 kindValues;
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
    float halfWidth;
    uint join;
    uint startCap;
    uint endCap;
};

struct PathCut
{
    float2 toCorner;
    bool isPossible;
};

struct PathSpace
{
    float2 right;
    float2 up;
};

struct PathPixel
{
    float2 position;
    float2 acrossPixelX;
    float2 acrossPixelY;
};

struct PathCoverage
{
    float distance;
    float unitsPerPixel;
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
static const uint roundJoin = 0;
static const uint miterJoin = 1;
static const uint roundCap = 0;
static const uint flatCap = 1;
static const uint startCapShift = 2;
static const uint endCapShift = 4;
static const uint styleMask = 3;
static const uint pixelsUnit = 0;
static const float brightestDarkText = 0.5;
static const float deviationsInShadow = 3;
static const float fadePixels = 1;
static const float smallest = 1e-20;
static const float farAway = 1e20;
static const float smallestDepth = 1e-5;
static const float smallestSlant = 0.01;
static const float pi = 3.14159265358979323846;
static const float slicesPerRing = 16;
static const float ringFadePixels = 2;
static const uint ellipseSteps = 4;
static const int mostPathNeighbors = 8;
static const float mostStretchAtCut = 0.05;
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

    float borderUnits = shape.widthUnit == pixelsUnit ? shape.borderWidth * unitsPerPixel : shape.borderWidth;
    return max(radius - borderUnits - unitsPerPixel * ringFadePixels, 0);
}

float2 getRingCorner(Shape shape, float2 corner, float4 center, float4 right, float4 up)
{
    float2 outward = getDirection(shape.variant - 0.5 + corner.x / 2);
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

PathSegment getPathSegment(Shape shape)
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
    segment.halfWidth = shape.halfThickness + shape.outsetPixels;
    segment.join = uint(shape.variant) & styleMask;
    segment.startCap = (uint(shape.variant) >> startCapShift) & styleMask;
    segment.endCap = (uint(shape.variant) >> endCapShift) & styleMask;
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

bool isOverlapping(float2 direction, float2 otherDirection, float lengthBetween, float halfWidth)
{
    float halfTurnSin = length(direction - otherDirection);
    float halfTurnCos = length(direction + otherDirection);
    return halfWidth * halfTurnSin * pathOverlapMargin > halfTurnCos * lengthBetween / 2;
}

bool isStretched(PathSpace space)
{
    float rightSquared = dot(space.right, space.right);
    float upSquared = dot(space.up, space.up);
    float difference = max(abs(rightSquared - upSquared), abs(dot(space.right, space.up)));
    return difference > mostStretchAtCut * rightSquared;
}

PathCut getPathCut(PathSegment segment, bool isAtEnd, ShapeAxes axes, bool isInPixels)
{
    float2 previous = isAtEnd ? segment.start : segment.previous;
    float2 joint = isAtEnd ? segment.end : segment.start;
    float2 next = isAtEnd ? segment.next : segment.end;
    float4 position = getPositionOnPlane(axes, joint);
    PathSpace space = getPathSpace(position, axes, isInPixels);
    float2 before = toSpace(space, joint - previous);
    float2 after = toSpace(space, next - joint);
    float2 direction = normalize(before);
    float2 nextDirection = normalize(after);
    float2 bisector = direction + nextDirection;
    float2 side = float2(-bisector.y, bisector.x);
    float bisectorSquared = max(dot(bisector, bisector), smallest);
    PathSpace pixelSpace = getPathSpace(position, axes, true);
    float fade = isInPixels ? fadePixels : fadePixels / max(length(pixelSpace.right), smallest);
    float reach = segment.halfWidth + fade * (1 + mostStretchAtCut);
    float2 toCorner = side * 2 * reach / bisectorSquared;
    bool hasNeighbor = (isAtEnd ? segment.toNext : segment.toPrevious) != 0;
    bool hasPerspective = axes.right.w != 0 || axes.up.w != 0;
    bool isEvenlyScaled = isInPixels ? !hasPerspective : !isStretched(pixelSpace);
    PathCut cut;
    cut.toCorner = isInPixels ? toPlane(space, toCorner * getOrientation(space)) : toCorner;
    cut.isPossible = hasNeighbor && isEvenlyScaled && !isOverlapping(direction, nextDirection, min(length(before), length(after)), reach);
    return cut;
}

int2 getPathNeighbors(uint shapeIndex, PathSegment segment, ShapeAxes axes, bool isInPixels, bool isAhead, bool isCut)
{
    float2 joint = isAhead ? segment.end : segment.start;
    PathSpace space = getPathSpace(getPositionOnPlane(axes, joint), axes, isInPixels);
    float2 direction = normalize(toSpace(space, segment.end - segment.start));
    float lengthBetween = 0;
    int offset = 0;
    int2 farthest = 0;
    int toNeighbor = isAhead ? segment.toNext : segment.toPrevious;
    for (int step = 1; step <= mostPathNeighbors && toNeighbor != 0 && lengthBetween < (pi + 1) * segment.halfWidth; step++)
    {
        offset += toNeighbor;
        PathSegment neighbor = getPathSegment(drawing.shapes[int(shapeIndex) + offset]);
        float2 startToEnd = toSpace(space, neighbor.end - neighbor.start);
        float neighborLength = length(startToEnd);
        if (step == 1 ? !isCut : isOverlapping(direction, startToEnd / neighborLength, lengthBetween, segment.halfWidth))
        {
            farthest = int2(offset, step);
        }

        lengthBetween += neighborLength;
        toNeighbor = isAhead ? neighbor.toNext : neighbor.toPrevious;
    }

    return farthest;
}

float getPastEnd(PathSegment segment, float2 direction, float2 nextDirection)
{
    if (segment.toNext == 0)
    {
        return segment.endCap == flatCap ? 0 : 1;
    }

    float turnCos = dot(direction, nextDirection);
    float turnSin = abs(direction.x * nextDirection.y - direction.y * nextDirection.x);
    if (turnCos > 0)
    {
        return turnSin;
    }

    float halfTurnCos = length(direction + nextDirection) / 2;
    bool isMiter = segment.join == miterJoin && halfTurnCos * segment.miterLimit >= 1;
    return isMiter ? 1 / halfTurnCos : 1;
}

float2 getPathCorner(PathSegment segment, bool isInPixels, float2 corner, ShapeAxes axes)
{
    bool isAtEnd = corner.x > 0;
    float2 joint = isAtEnd ? segment.end : segment.start;
    PathCut cut = getPathCut(segment, isAtEnd, axes, isInPixels);
    if (cut.isPossible)
    {
        return joint + cut.toCorner * corner.y;
    }

    float4 position = getPositionOnPlane(axes, joint);
    PathSpace space = getPathSpace(position, axes, isInPixels);
    float2 direction = normalize(toSpace(space, segment.end - segment.start));
    float2 nextDirection = segment.toNext == 0 ? direction : normalize(toSpace(space, segment.next - segment.end));
    float pastStart = segment.toPrevious == 0 && segment.startCap != flatCap ? 1 : 0;
    float past = (isAtEnd ? getPastEnd(segment, direction, nextDirection) : pastStart) * segment.halfWidth;
    float2 side = float2(-direction.y, direction.x);
    if (!isInPixels)
    {
        float4 along = axes.right * direction.x + axes.up * direction.y;
        float4 across = axes.right * side.x + axes.up * side.y;
        float2 fade = getUnitsPerPixel(position, along, across, smallestSlant) * fadePixels;
        return joint + direction * corner.x * (past + fade.x) + side * corner.y * (segment.halfWidth + fade.y);
    }

    float2 pixels = direction * corner.x * (past + fadePixels) + side * getOrientation(space) * corner.y * (segment.halfWidth + fadePixels);
    return joint + toPlane(space, pixels);
}

PathPixel getPathPixel(Shape shape, float2 fromCenter)
{
    ShapeAxes axes = getShapeAxes(shape);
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
    pixel.position = float2(dot(toX, inImage), dot(toY, inImage)) / scale;
    pixel.acrossPixelX = (float2(toX.x, toY.x) - pixel.position * toScale.x) / scale * 2 / drawing.imageSize.x;
    pixel.acrossPixelY = (float2(toX.y, toY.y) - pixel.position * toScale.y) / scale * 2 / drawing.imageSize.y;
    return pixel;
}

PathSpace getPixelSpace(PathPixel pixel)
{
    float2 acrossX = pixel.acrossPixelX;
    float2 acrossY = pixel.acrossPixelY;
    float area = acrossX.x * acrossY.y - acrossX.y * acrossY.x;
    float unitsPerArea = (area < 0 ? -1 : 1) / max(abs(area), smallest);
    PathSpace space;
    space.right = float2(acrossY.y, -acrossX.y) * unitsPerArea;
    space.up = float2(-acrossY.x, acrossX.x) * unitsPerArea;
    return space;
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

Edge getStrokeEdge(float2 point, float2 direction, float halfWidth)
{
    float2 side = float2(-direction.y, direction.x);
    float offset = -dot(point, side);
    return createEdge(abs(offset) - halfWidth, offset < 0 ? -side : side);
}

Edge getRoundEndEdge(float2 point, float2 outward, float halfWidth)
{
    float distance = length(point);
    return createEdge(distance - halfWidth, distance > 0 ? -point / distance : outward);
}

Edge getBevelEdge(PathSegment segment, float2 joint, float2 direction, float2 nextDirection)
{
    float2 outward = direction - nextDirection;
    float turn = length(outward);
    float halfTurnCos = length(direction + nextDirection) / 2;
    bool isMiter = segment.join == miterJoin && halfTurnCos * segment.miterLimit >= 1;
    if (isMiter || turn < smallestTurn)
    {
        return createEdge(-farAway, direction);
    }

    outward /= turn;
    return createEdge(-dot(joint, outward) - segment.halfWidth * halfTurnCos, outward);
}

Edge getPathSegmentEdge(PathSegment segment, float2 position, PathSpace space, bool2 hasWholeEnds)
{
    float halfWidth = segment.halfWidth;
    float2 previous = toSpace(space, segment.previous - position);
    float2 start = toSpace(space, segment.start - position);
    float2 end = toSpace(space, segment.end - position);
    float2 next = toSpace(space, segment.next - position);
    float2 direction = normalize(end - start);
    float2 nextDirection = normalize(next - end);
    float beforeStart = dot(start, direction);
    float afterEnd = -dot(end, direction);
    bool isStart = segment.toPrevious == 0;
    bool isEnd = segment.toNext == 0;
    bool isBeforeNext = dot(end, nextDirection) > -pathJointOverlap * halfWidth;
    if ((!isStart && beforeStart > 0 && !hasWholeEnds.x) || (!isEnd && afterEnd > 0 && !isBeforeNext && !hasWholeEnds.y))
    {
        return createEdge(farAway, direction);
    }

    if (beforeStart > 0 && isStart && segment.startCap == roundCap)
    {
        return getRoundEndEdge(start, -direction, halfWidth);
    }

    if (afterEnd > 0 && isEnd && segment.endCap == roundCap)
    {
        return getRoundEndEdge(end, direction, halfWidth);
    }

    Edge edge = getStrokeEdge(start, direction, halfWidth);
    if (!isEnd && afterEnd > 0)
    {
        Edge joinEdge = getStrokeEdge(end, nextDirection, halfWidth);
        edge = segment.join == roundJoin ? getRoundEndEdge(end, direction, halfWidth) : getOuterEdge(edge, joinEdge);
    }

    if (!isStart && beforeStart > 0)
    {
        Edge joinEdge = getStrokeEdge(start, normalize(start - previous), halfWidth);
        edge = segment.join == roundJoin ? getRoundEndEdge(start, -direction, halfWidth) : getOuterEdge(edge, joinEdge);
    }

    if (!isStart && segment.join != roundJoin)
    {
        edge = getOuterEdge(edge, getBevelEdge(segment, start, normalize(start - previous), direction));
    }

    if (!isEnd && segment.join != roundJoin)
    {
        edge = getOuterEdge(edge, getBevelEdge(segment, end, direction, nextDirection));
    }

    float lengthScale = length(end - start) / length(segment.end - segment.start);
    if (segment.startCap != roundCap)
    {
        float pastCap = segment.startCap == flatCap ? 0 : halfWidth;
        edge = getOuterEdge(edge, createEdge((isStart ? beforeStart : min(beforeStart, 0)) - segment.lengthBefore * lengthScale - pastCap, -direction));
    }

    if (segment.endCap != roundCap)
    {
        float pastCap = segment.endCap == flatCap ? 0 : halfWidth;
        edge = getOuterEdge(edge, createEdge((isEnd ? afterEnd : min(afterEnd, 0)) - segment.lengthAfter * lengthScale - pastCap, direction));
    }

    return edge;
}

float getUnitsAcrossPixel(float2 outward, float2 acrossPixelX, float2 acrossPixelY)
{
    return max(length(float2(dot(outward, acrossPixelX), dot(outward, acrossPixelY))), smallest);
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

PathCoverage getPathCoverage(Rasterized rasterized)
{
    PathPixel pixel = getPathPixel(drawing.shapes[rasterized.shapeIndex], rasterized.fromCenter);
    bool isInPixels = rasterized.widthUnit == pixelsUnit;
    PathSpace space = getPlaneSpace();
    if (isInPixels)
    {
        space = getPixelSpace(pixel);
    }

    PathCoverage coverage;
    coverage.distance = farAway;
    coverage.unitsPerPixel = 1;
    int nearest = -1;
    int index = int(rasterized.shapeIndex) + int(rasterized.halfSize.x);
    uint count = uint(rasterized.halfSize.y);
    int2 toCutNeighbors = int2(rasterized.kindValues.xy);
    bool2 hasWholeEnds = count == 1 && toCutNeighbors != 0;
    for (uint neighbor = 0; neighbor < count; neighbor++)
    {
        PathSegment segment = getPathSegment(drawing.shapes[index]);
        Edge edge = getPathSegmentEdge(segment, pixel.position, space, hasWholeEnds);
        float unitsPerPixel = isInPixels ? 1 : getUnitsAcrossPixel(edge.outward, pixel.acrossPixelX, pixel.acrossPixelY);
        float distance = edge.distance / unitsPerPixel;
        if (distance < coverage.distance || (distance == coverage.distance && index < nearest))
        {
            nearest = index;
            coverage.distance = distance;
            coverage.unitsPerPixel = unitsPerPixel;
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

bool isAwayFromEdges(Rasterized rasterized, float mostUnitsPerPixel)
{
    float4 radii = rasterized.cornerRadii;
    float largestRadius = max(max(radii.x, radii.y), max(radii.z, radii.w));
    float borderUnits = rasterized.widthUnit == pixelsUnit ? rasterized.borderWidth * mostUnitsPerPixel : rasterized.borderWidth;
    float2 toSides = rasterized.halfSize - abs(rasterized.fromCenter);
    return min(toSides.x, toSides.y) > max(largestRadius, borderUnits) + mostUnitsPerPixel;
}

Rasterized rasterize(Shape shape, uint shapeIndex, ShapeAxes axes, float2 fromCenter)
{
    float4 color = unpackUnorm4x8ToFloat(shape.color);
    Rasterized rasterized;
    rasterized.position = getPositionOnPlane(axes, fromCenter);
    rasterized.fromCenter = fromCenter;
    rasterized.halfSize = shape.halfSize;
    rasterized.cornerRadii = min(shape.cornerRadii, min(shape.halfSize.x, shape.halfSize.y));
    rasterized.outsetPixels = shape.outsetPixels;
    rasterized.color = toTargetColor(color);
    rasterized.borderColor = toTargetColor(unpackUnorm4x8ToFloat(shape.borderColor));
    rasterized.borderWidth = shape.borderWidth;
    rasterized.widthUnit = shape.widthUnit;
    rasterized.kindValues = shape.kindValues;
    rasterized.kind = shape.kind;
    rasterized.distanceRange = shape.distanceRange;
    rasterized.deviation = shape.deviation;
    rasterized.darkness = getDarkness(color.rgb);
    rasterized.shapeIndex = shapeIndex;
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
    if (shape.variant > 0)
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
    return rasterize(shape, shapeIndex, axes, fromCenter);
}

float4 getBorderedColor(Rasterized rasterized, float distance, float unitsPerPixel, float coverage)
{
    float borderPixels = rasterized.widthUnit == pixelsUnit ? rasterized.borderWidth : rasterized.borderWidth / unitsPerPixel;
    float border = rasterized.borderWidth > 0 ? saturate(0.5 + distance + borderPixels) : 0;
    float opacity = lerp(rasterized.color.a, rasterized.borderColor.a, border);
    float3 blended = lerp(rasterized.color.rgb * rasterized.color.a, rasterized.borderColor.rgb * rasterized.borderColor.a, border);
    return float4(blended / max(opacity, smallest), opacity * coverage);
}

float4 getColor(Rasterized rasterized, bool isForUi)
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

    float coverage = clamp(0.5 - distance, 0, saturate(2 * halfThicknessPixels));

    if (rasterized.kind == colorSquareKind || rasterized.kind == hueStripKind)
    {
        return float4(getGradientColor(rasterized), coverage);
    }

    return getBorderedColor(rasterized, distance, unitsPerPixel, coverage);
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    return getColor(rasterized, false);
}

[shader("fragment")]
float4 uiFragmentMain(Rasterized rasterized) : SV_Target
{
    return getColor(rasterized, true);
}

[shader("vertex")]
Rasterized pathVertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    uint shapeIndex = drawing.firstShape + instanceIndex;
    Shape shape = drawing.shapes[shapeIndex];
    ShapeAxes axes = getShapeAxes(shape);
    PathSegment segment = getPathSegment(shape);
    bool isInPixels = shape.widthUnit == pixelsUnit;
    float2 fromCenter = getPathCorner(segment, isInPixels, corners[vertexIndex], axes);
    bool isStartCut = getPathCut(segment, false, axes, isInPixels).isPossible;
    bool isEndCut = getPathCut(segment, true, axes, isInPixels).isPossible;
    int2 behind = getPathNeighbors(shapeIndex, segment, axes, isInPixels, false, isStartCut);
    int2 ahead = getPathNeighbors(shapeIndex, segment, axes, isInPixels, true, isEndCut);
    if (behind.y + ahead.y > 0)
    {
        behind = isStartCut && behind.y == 0 ? int2(segment.toPrevious, 1) : behind;
        ahead = isEndCut && ahead.y == 0 ? int2(segment.toNext, 1) : ahead;
    }

    Rasterized rasterized = rasterize(shape, shapeIndex, axes, fromCenter);
    rasterized.halfSize = float2(behind.x, behind.y + 1 + ahead.y);
    rasterized.kindValues.xy = float2(isStartCut ? segment.toPrevious : 0, isEndCut ? segment.toNext : 0);
    return rasterized;
}

[shader("fragment")]
float4 pathFragmentMain(Rasterized rasterized) : SV_Target
{
    PathCoverage path = getPathCoverage(rasterized);
    if (!path.isDrawnByThis)
    {
        return 0;
    }

    float halfWidthPixels = drawing.shapes[rasterized.shapeIndex].halfThickness / path.unitsPerPixel + rasterized.outsetPixels;
    float coverage = clamp(0.5 - path.distance, 0, saturate(2 * halfWidthPixels));
    return getBorderedColor(rasterized, path.distance, path.unitsPerPixel, coverage);
}
