// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class GamepadFunctionsTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.1f, -0.2f)]
    [InlineData(GamepadFunctions.DeadZone, 0)]
    [InlineData(float.NaN, 0)]
    public void WhenAStickIsInTheDeadZone_ThenItIsInTheMiddle(float x, float y)
    {
        Assert.Equal(Vector2.Zero, GamepadFunctions.GetStickPosition(new Vector2(x, y)));
    }

    [Fact]
    public void WhenAStickJustLeavesTheDeadZone_ThenItsPositionStartsNearTheMiddle()
    {
        var position = GamepadFunctions.GetStickPosition(new Vector2(0, -GamepadFunctions.DeadZone - 0.0076f));

        Assert.Equal(0, position.X);
        Assert.Equal(-0.01f, position.Y, 0.0001f);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, -1)]
    [InlineData(1, 1)]
    [InlineData(-0.8f, 0.9f)]
    public void WhenAStickIsAsFarAsItGoes_ThenItsLengthIsOneInTheSameDirection(float x, float y)
    {
        var measuredPosition = new Vector2(x, y);

        var position = GamepadFunctions.GetStickPosition(measuredPosition);

        Assert.Equal(1, position.Length(), 0.0001f);
        Assert.Equal(measuredPosition.Length(), Vector2.Dot(measuredPosition, position), 0.0001f);
        Assert.True(GamepadFunctions.IsStickPosition(position));
    }

    [Theory]
    [InlineData(0.25f, false, false)]
    [InlineData(0.25f, true, true)]
    [InlineData(0.31f, false, true)]
    [InlineData(0.19f, true, false)]
    public void WhenATriggerIsHalfway_ThenItStaysAsItWas(
        float pressedShare,
        bool wasDown,
        bool isDown)
    {
        Assert.Equal(isDown, GamepadFunctions.IsTriggerDown(pressedShare, wasDown));
    }
}
