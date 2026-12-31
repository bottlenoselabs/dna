// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal struct MultiplayerRules
{
    public const int MostPlayers = 8;
    public const int MostInputBytes = 16;
    public const int MostStepsPerSecond = 120;
    public const int VersionBytes = 64;
    public const int MostWorldBytes = 3 * 1024 * 1024;
    public const int WorldPieceBytes = 1100;
    public const int MostConfirmedStepsAtOnce = 30;

    private const int SecondsOfSteps = 10;

    public static readonly TimeSpan ResendTime = TimeSpan.FromMilliseconds(100);
    public static readonly TimeSpan SilenceTime = TimeSpan.FromSeconds(5);

    public MultiplayerVersion Version;
    public int PlayerCount;
    public int InputBytes;
    public int StepsPerSecond;

    public readonly int StepCapacity => SecondsOfSteps * StepsPerSecond;

    public readonly int MostGuessedSteps => Math.Max(StepsPerSecond / 2, 1);

    public static Result Create(in MultiplayerOptions options, out MultiplayerRules rules)
    {
        rules = default;
        if (options.PlayerCount is < 2 or > MostPlayers)
        {
            return Error.Create(ErrorCode.OutOfRange, "A multiplayer game has 2 to {0} players, and the options ask for {1}."u8, MostPlayers, options.PlayerCount);
        }

        if (options.InputBytes is < 1 or > MostInputBytes)
        {
            return Error.Create(ErrorCode.OutOfRange, "A multiplayer game's input has 1 to {0} bytes, and the options ask for {1}."u8, MostInputBytes, options.InputBytes);
        }

        if (options.StepsPerSecond is < 1 or > MostStepsPerSecond)
        {
            return Error.Create(ErrorCode.OutOfRange, "A multiplayer game has 1 to {0} steps per second, and the options ask for {1}."u8, MostStepsPerSecond, options.StepsPerSecond);
        }

        if (options.Version.IsEmpty || options.Version.Length > VersionBytes)
        {
            return Error.Create(ErrorCode.OutOfRange, "A multiplayer game's version has 1 to {0} bytes, and the options have {1}."u8, VersionBytes, options.Version.Length);
        }

        rules = new MultiplayerRules
        {
            PlayerCount = options.PlayerCount,
            InputBytes = options.InputBytes,
            StepsPerSecond = options.StepsPerSecond
        };
        options.Version.AsUtf8().CopyTo(rules.Version[..]);
        return Result.Success;
    }
}
