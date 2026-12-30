// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    internal const float DefaultSafeAreaPercent = 90;
    private const float SmallestSafeAreaPercent = 80;
    private const float LargestSafeAreaPercent = 100;
    private const float SafeAreaStep = 5;
    private const float VolumeStep = 5;
    private const int MaximumNumberLength = 3;

    internal static float SafeAreaPercent
    {
        get => Ui.State.SafeAreaPercent;
        set => Ui.State.SafeAreaPercent = Math.Clamp(value, SmallestSafeAreaPercent, LargestSafeAreaPercent);
    }

    internal static bool IsMotionReduced
    {
        get => Ui.State.IsMotionReduced;
        set => Ui.State.IsMotionReduced = value;
    }

    private static StringSpan SafeAreaPath => "safe-area.txt"u8;

    private static StringSpan ReduceMotionPath => "reduce-motion.txt"u8;

    private static StringSpan FrameRatePath => "frame-rate.txt"u8;

    private static StringSpan FullScreenPath => "full-screen.txt"u8;

    private static StringSpan VolumePath => "volume.txt"u8;

    private static StringSpan MusicVolumePath => "music-volume.txt"u8;

    private static StringSpan EffectsVolumePath => "effects-volume.txt"u8;

    private static bool AreSettingsKept => (App.HasWindow || App.SharedState.IsShownInStudio) && !App.IsRecordingOrReplaying;

    public static void ReadSettings()
    {
        if (!AreSettingsKept)
        {
            return;
        }

        if (!App.IsSafeMode)
        {
            App.IsFullScreen = ReadNumber(FullScreenPath, 0) != 0;
        }

        Ui.State.IsFullScreenKept = App.IsFullScreen;
        Ui.State.AreSettingsRead = true;
        if (App.IsSafeMode)
        {
            return;
        }

        SafeAreaPercent = ReadNumber(SafeAreaPath, (int)DefaultSafeAreaPercent);
        IsMotionReduced = ReadNumber(ReduceMotionPath, 0) != 0;
        App.FrameRateTarget = ReadNumber(FrameRatePath, FrameRates.BestPerformance);
        Audio.VolumePercent = ReadNumber(VolumePath, Audio.DefaultVolumePercent);
        Audio.MusicVolumePercent = ReadNumber(MusicVolumePath, Audio.DefaultVolumePercent);
        Audio.EffectsVolumePercent = ReadNumber(EffectsVolumePath, Audio.DefaultVolumePercent);
    }

    public static GpuViewport GetSafeArea(in GpuViewport area)
    {
        var margin = GetMargin(ref Ui.State, area.Size);
        return new GpuViewport
        {
            Position = area.Position + margin,
            Size = area.Size - (margin * 2)
        };
    }

    public static void MenuSafeArea()
    {
        var options = new GameUiMenuSliderOptions
        {
            Minimum = SmallestSafeAreaPercent,
            Maximum = LargestSafeAreaPercent,
            Step = SafeAreaStep,
            Unit = "%"u8,
            Hint = "How much of the screen menus and the HUD use. Lower it if an edge is cut off."u8
        };
        var percent = SafeAreaPercent;
        if (MenuSlider("Safe area"u8, ref percent, options))
        {
            SetSafeArea(percent);
        }
    }

    public static void ResetSafeArea()
    {
        SetSafeArea(DefaultSafeAreaPercent);
    }

    public static void MenuReduceMotion()
    {
        var options = new GameUiMenuRowOptions { Hint = "Turns the menus' fades into cuts."u8 };
        var isReduced = IsMotionReduced;
        if (MenuToggle("Reduce motion"u8, ref isReduced, options))
        {
            SetReduceMotion(isReduced);
        }
    }

    public static void ResetReduceMotion()
    {
        SetReduceMotion(false);
    }

    public static void MenuFrameRate()
    {
        var displayFrameRate = App.DisplayFrameRate;
        var options = new GameUiMenuRowOptions
        {
            Hint = "Fewer frames a second use less power, but the game feels slower to respond."u8
        };
        var target = FrameRates.GetOffered(App.FrameRateTarget, displayFrameRate);
        var change = MenuChoice("Frame rate"u8, GetFrameRateName(target), options);
        if (change != 0)
        {
            SetFrameRateTarget(FrameRates.Change(target, change, displayFrameRate));
        }
    }

    public static void ResetFrameRate()
    {
        SetFrameRateTarget(FrameRates.BestPerformance);
    }

    public static void MenuFullScreen()
    {
        if (TargetPlatform.IsBrowser)
        {
            return;
        }

        var options = new GameUiMenuRowOptions { Hint = "Fills the screen with the game."u8 };
        var isFullScreen = App.IsFullScreen;
        if (MenuToggle("Full screen"u8, ref isFullScreen, options))
        {
            App.IsFullScreen = isFullScreen;
        }
    }

    public static void ResetFullScreen()
    {
        App.IsFullScreen = false;
    }

    public static bool MenuVolume()
    {
        var percent = Audio.VolumePercent;
        if (!VolumeSlider("Global volume"u8, "How loud the game is."u8, ref percent))
        {
            return false;
        }

        SetVolume(percent);
        return true;
    }

    public static void ResetVolume()
    {
        SetVolume(Audio.DefaultVolumePercent);
    }

    public static void MenuMusicVolume()
    {
        var percent = Audio.MusicVolumePercent;
        if (VolumeSlider("Music"u8, "How loud the music is."u8, ref percent))
        {
            SetMusicVolume(percent);
        }
    }

    public static void ResetMusicVolume()
    {
        SetMusicVolume(Audio.DefaultVolumePercent);
    }

    public static bool MenuEffectsVolume()
    {
        var percent = Audio.EffectsVolumePercent;
        if (!VolumeSlider("Effects"u8, "How loud everything but the music is."u8, ref percent))
        {
            return false;
        }

        SetEffectsVolume(percent);
        return true;
    }

    public static void ResetEffectsVolume()
    {
        SetEffectsVolume(Audio.DefaultVolumePercent);
    }

    internal static void KeepFullScreen(ref UiState state)
    {
        var isFullScreen = App.IsFullScreen;
        if (!state.AreSettingsRead || state.IsFullScreenKept == isFullScreen)
        {
            return;
        }

        state.IsFullScreenKept = isFullScreen;
        WriteNumber(FullScreenPath, isFullScreen ? 1 : 0);
    }

    private static StringSpan GetFrameRateName(int target)
    {
        return target switch
        {
            FrameRates.Balanced => "60 frames a second"u8,
            FrameRates.BestPowerEfficiency => "Best power efficiency (30)"u8,
            _ => "Best performance"u8
        };
    }

    private static void SetFrameRateTarget(int target)
    {
        App.FrameRateTarget = target;
        if (AreSettingsKept)
        {
            WriteNumber(FrameRatePath, target);
        }
    }

    private static bool VolumeSlider(
        StringSpan label,
        StringSpan hint,
        ref int percent)
    {
        var options = new GameUiMenuSliderOptions
        {
            Maximum = 100,
            Step = VolumeStep,
            Unit = "%"u8,
            Hint = hint
        };
        var chosen = (float)percent;
        if (!MenuSlider(label, ref chosen, options))
        {
            return false;
        }

        percent = (int)chosen;
        return true;
    }

    private static void SetVolume(int percent)
    {
        Audio.VolumePercent = percent;
        KeepVolume(VolumePath, percent);
    }

    private static void SetMusicVolume(int percent)
    {
        Audio.MusicVolumePercent = percent;
        KeepVolume(MusicVolumePath, percent);
    }

    private static void SetEffectsVolume(int percent)
    {
        Audio.EffectsVolumePercent = percent;
        KeepVolume(EffectsVolumePath, percent);
    }

    private static void KeepVolume(StringSpan path, int percent)
    {
        if (AreSettingsKept)
        {
            WriteNumber(path, percent);
        }
    }

    private static void SetSafeArea(float percent)
    {
        SafeAreaPercent = percent;
        if (AreSettingsKept)
        {
            WriteNumber(SafeAreaPath, (int)percent);
        }
    }

    private static void SetReduceMotion(bool isReduced)
    {
        IsMotionReduced = isReduced;
        if (AreSettingsKept)
        {
            WriteNumber(ReduceMotionPath, isReduced ? 1 : 0);
        }
    }

    private static Vector2 GetMargin(ref UiState state, Vector2 size)
    {
        return size * ((100 - state.SafeAreaPercent) / 200);
    }

    internal static int ReadNumber(StringSpan path, int numberIfNotKept)
    {
        if (!Files.Exists(FileFolder.PlayerData, path))
        {
            return numberIfNotKept;
        }

        Span<byte> text = stackalloc byte[MaximumNumberLength];
        var file = Files.Open(FileFolder.PlayerData, path);
        var read = file.Read(text, 0);
        file.Close();
        if (!read.TryGetValue(out var length) || length == 0)
        {
            return numberIfNotKept;
        }

        var number = 0;
        foreach (var digit in text[..length])
        {
            if (!char.IsAsciiDigit((char)digit))
            {
                return numberIfNotKept;
            }

            number = (number * 10) + digit - '0';
        }

        return number;
    }

    internal static void WriteNumber(StringSpan path, int number)
    {
        var text = Memory.LocalStack.CreateStringBounded(MaximumNumberLength);
        _ = text.AppendFormat("{0}"u8, number);
        var replaced = Files.Replace(FileFolder.PlayerData, path, text.AsUtf8());
        text.Destroy();
        if (replaced.IsError)
        {
            Log.Warning("The next game won't have this setting: {0}"u8, replaced.Error);
        }
    }
}
