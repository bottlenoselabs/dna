// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class RayTests : IDisposable
{
    private const float Tolerance = 0.0001f;

    public RayTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(0.6f, 4.2f)]
    [InlineData(1, 5)]
    public void WhenARayMeetsASphere_ThenTheDistanceIsToWhereItFirstDoes(float height, float expected)
    {
        var ray = new Ray(new Vector3(0, height, 5), new Vector3(0, 0, -3));
        var sphere = new Sphere(Vector3.Zero, 1);

        var isHit = ray.TryHit(sphere, out var distance);

        Assert.True(isHit);
        Assert.Equal(expected, distance, Tolerance);
        Assert.Equal(1, ray.GetPoint(distance).Length(), Tolerance);
    }

    [Theory]
    [InlineData(1.01f, 5, -1)]
    [InlineData(0, 5, 1)]
    [InlineData(0, 5, 0)]
    [InlineData(float.NaN, 5, -1)]
    public void GivenARayThatPassesOrPointsAway_WhenItIsTriedOnASphere_ThenItMisses(
        float height,
        float depth,
        float directionZ)
    {
        var ray = new Ray(new Vector3(0, height, depth), new Vector3(0, 0, directionZ));

        var isHit = ray.TryHit(new Sphere(Vector3.Zero, 1), out _);

        Assert.False(isHit);
    }

    [Fact]
    public void GivenARayThatStartsInsideASphere_WhenItIsTriedOnIt_ThenItHitsAtOnce()
    {
        var ray = new Ray(new Vector3(2, 0, 0.5f), Vector3.UnitZ);

        var isHit = ray.TryHit(new Sphere(new Vector3(2, 0, 0), 1), out var distance);

        Assert.True(isHit);
        Assert.Equal(0, distance);
    }

    [Theory]
    [InlineData(2000, 0.05f)]
    [InlineData(0.05f, 2000)]
    [InlineData(0.05f, float.PositiveInfinity)]
    public void WhenARayIsCreatedFromAPlaceOnTheImage_ThenItGoesThroughWhatIsDrawnThere(float nearDistance, float farDistance)
    {
        var worldToCamera = Matrix4x4.CreateLookAt(new Vector3(3, 2, 6), new Vector3(0, 1, 0), Vector3.UnitY);
        var worldToImage = worldToCamera * Matrix4x4.CreatePerspectiveFieldOfView(1, 16f / 9, nearDistance, farDistance);
        var drawn = new Vector3(1, 1.5f, -2);
        var onImage = Vector4.Transform(new Vector4(drawn, 1), worldToImage);
        var place = new Vector2(1 + (onImage.X / onImage.W), 1 - (onImage.Y / onImage.W)) / 2;

        var ray = Ray.CreateFromImage(place, worldToImage);

        var distance = Vector3.Distance(ray.Origin, drawn);
        Assert.True(Vector3.Distance(drawn, ray.GetPoint(distance)) < 0.001f);
        Assert.Equal(0.05f, -Vector3.Transform(ray.Origin, worldToCamera).Z, Tolerance);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAMatrixThatCannotBeInverted_WhenARayIsCreatedFromAnImage_ThenACheckFails()
    {
        _ = Ray.CreateFromImage(new Vector2(0.5f), Matrix4x4.CreateScale(0));

        Assert.Contains("A ray needs a matrix", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }
}
