// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class InputTests : IDisposable
{
    public InputTests()
    {
        Input.Reset();
    }

    public void Dispose()
    {
        Input.Reset();
    }

    [Fact]
    public void AKeyIsDownUntilItIsReleased()
    {
        Input.SetKey(Key.W, true);
        Assert.False(Input.IsDown(Key.W));

        Input.BeginFrame();
        Assert.True(Input.IsDown(Key.W));
        Assert.True(Input.WasPressed(Key.W));
        Assert.False(Input.IsDown(Key.A));

        Input.BeginFrame();
        Assert.True(Input.IsDown(Key.W));
        Assert.False(Input.WasPressed(Key.W));

        Input.SetKey(Key.W, false);
        Input.BeginFrame();
        Assert.False(Input.IsDown(Key.W));
        Assert.True(Input.WasReleased(Key.W));

        Input.BeginFrame();
        Assert.False(Input.WasReleased(Key.W));
    }

    [Fact]
    public void APressBetweenTwoFramesIsntLost()
    {
        Input.SetKey(Key.Space, true);
        Input.SetKey(Key.Space, false);
        Input.SetMouseButton(MouseButton.Left, true);
        Input.SetMouseButton(MouseButton.Left, false);
        Input.BeginFrame();

        Assert.True(Input.WasPressed(Key.Space));
        Assert.True(Input.WasReleased(Key.Space));
        Assert.False(Input.IsDown(Key.Space));
        Assert.True(Input.WasPressed(MouseButton.Left));
        Assert.False(Input.IsDown(MouseButton.Left));
    }

    [Fact]
    public void EveryKeyIsItsOwn()
    {
        foreach (var key in Enum.GetValues<Key>())
        {
            Input.Reset();
            Input.SetKey(key, true);
            Input.BeginFrame();

            foreach (var other in Enum.GetValues<Key>())
            {
                Assert.Equal(key == other && key != Key.None, Input.IsDown(other));
            }
        }
    }

    [Fact]
    public void LosingTheFocusReleasesEverything()
    {
        Input.SetKey(Key.LeftShift, true);
        Input.SetMouseButton(MouseButton.Right, true);
        Input.BeginFrame();

        Input.ReleaseAll();
        Input.BeginFrame();

        Assert.False(Input.IsDown(Key.LeftShift));
        Assert.True(Input.WasReleased(Key.LeftShift));
        Assert.False(Input.IsDown(MouseButton.Right));
        Assert.True(Input.WasReleased(MouseButton.Right));
    }

    [Fact]
    public void TheMouseAddsUpItsMovementInAFrame()
    {
        Input.SetMousePosition(new Vector2(10, 20));
        Input.AddMouseMovement(new Vector2(3, 4));
        Input.AddMouseMovement(new Vector2(1, -1));
        Input.AddMouseWheel(new Vector2(0, 1));
        Input.AddMouseWheel(new Vector2(0, 0.5f));
        Input.BeginFrame();

        Assert.Equal(new Vector2(10, 20), Input.MousePosition);
        Assert.Equal(new Vector2(4, 3), Input.MouseMovement);
        Assert.Equal(new Vector2(0, 1.5f), Input.MouseWheel);

        Input.BeginFrame();

        Assert.Equal(new Vector2(10, 20), Input.MousePosition);
        Assert.Equal(Vector2.Zero, Input.MouseMovement);
        Assert.Equal(Vector2.Zero, Input.MouseWheel);
    }
}
