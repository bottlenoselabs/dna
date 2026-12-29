// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class ControlsFunctions
{
    public const int Bytes = sizeof(byte) + (2 * sizeof(float));

    private const int RunLeft = 1;
    private const int RunRight = 2;
    private const int Jump = 4;
    private const int Shoot = 8;
    private const float FarthestAim = 100_000;

    public static void Write(in Controls controls, Span<byte> bytes)
    {
        var buttons = controls.RunDirection < 0 ? RunLeft : 0;
        buttons |= controls.RunDirection > 0 ? RunRight : 0;
        buttons |= controls.IsJumping ? Jump : 0;
        buttons |= controls.IsShooting ? Shoot : 0;
        bytes[0] = (byte)buttons;
        BinaryPrimitives.WriteSingleLittleEndian(bytes[sizeof(byte)..], controls.AimAt.X);
        BinaryPrimitives.WriteSingleLittleEndian(bytes[(sizeof(byte) + sizeof(float))..], controls.AimAt.Y);
    }

    public static Controls Read(ReadOnlySpan<byte> bytes)
    {
        var buttons = bytes[0];
        var right = (buttons & RunRight) != 0 ? 1 : 0;
        var left = (buttons & RunLeft) != 0 ? 1 : 0;
        var aimAtX = BinaryPrimitives.ReadSingleLittleEndian(bytes[sizeof(byte)..]);
        var aimAtY = BinaryPrimitives.ReadSingleLittleEndian(bytes[(sizeof(byte) + sizeof(float))..]);
        return new Controls
        {
            RunDirection = right - left,
            IsJumping = (buttons & Jump) != 0,
            IsShooting = (buttons & Shoot) != 0,
            AimAt = new Vector2(ReadAim(aimAtX), ReadAim(aimAtY))
        };
    }

    private static float ReadAim(float aim)
    {
        return float.IsFinite(aim) ? Math.Clamp(aim, -FarthestAim, FarthestAim) : 0;
    }
}
