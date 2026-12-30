// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class PerspectiveTests : IDisposable
{
    private const float Tolerance = 0.000001f;

    public PerspectiveTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void GivenTheNearDistanceFirst_WhenAPerspectiveIsCreated_ThenDepthGoesFromZeroToOne()
    {
        var cameraToScreen = Matrix4x4.CreatePerspectiveFieldOfView(1, 1, 0.05f, 2000);

        Assert.Equal(0, GetDepth(cameraToScreen, 0.05f), Tolerance);
        Assert.Equal(1, GetDepth(cameraToScreen, 2000), Tolerance);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenTheFarDistanceFirst_WhenAPerspectiveIsCreated_ThenDepthGoesFromOneToZero()
    {
        var cameraToScreen = Matrix4x4.CreatePerspectiveFieldOfView(1, 1, 2000, 0.05f);

        Assert.Equal(1, GetDepth(cameraToScreen, 0.05f), Tolerance);
        Assert.Equal(0, GetDepth(cameraToScreen, 2000), Tolerance);
        Assert.Empty(FailedChecks.Messages);
    }

    [Fact]
    public void GivenAnInfiniteFarDistance_WhenAPerspectiveIsCreated_ThenDepthGoesFromZeroTowardsOne()
    {
        var cameraToScreen = Matrix4x4.CreatePerspectiveFieldOfView(1, 1, 0.05f, float.PositiveInfinity);

        Assert.Equal(0, GetDepth(cameraToScreen, 0.05f), Tolerance);
        Assert.Equal(0.5f, GetDepth(cameraToScreen, 0.1f), Tolerance);
        Assert.Empty(FailedChecks.Messages);
    }

    [Theory]
    [InlineData(0, 1, 2)]
    [InlineData(MathF.PI, 1, 2)]
    [InlineData(float.NaN, 1, 2)]
    [InlineData(1, 0, 2)]
    [InlineData(1, 2, 0)]
    [InlineData(1, 2, 2)]
    [InlineData(1, float.NaN, 2)]
    [InlineData(1, 2, float.NaN)]
    [InlineData(1, float.PositiveInfinity, 2)]
    public void GivenAFieldOfViewOrDistancesThatCannotBe_WhenAPerspectiveIsCreated_ThenACheckFails(
        float fieldOfView,
        float nearDistance,
        float farDistance)
    {
        _ = Matrix4x4.CreatePerspectiveFieldOfView(fieldOfView, 1, nearDistance, farDistance);

        Assert.Contains("A perspective needs", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    private static float GetDepth(in Matrix4x4 cameraToScreen, float distance)
    {
        var onScreen = Vector4.Transform(new Vector4(0, 0, -distance, 1), cameraToScreen);
        return onScreen.Z / onScreen.W;
    }
}
