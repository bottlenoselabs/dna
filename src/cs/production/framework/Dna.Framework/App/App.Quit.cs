// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class App
{
    public static bool HasUnsavedWork
    {
        get => SharedState.HasUnsavedWork;
        set => SharedState.HasUnsavedWork = value;
    }

    public static bool IsQuitAsked => SharedState.IsQuitAsked && HasUnsavedWork;

    public static void AskToQuit()
    {
        SharedState.IsQuitAsked = true;
    }

    public static void CancelQuit()
    {
        SharedState.IsQuitAsked = false;
    }

    public static void QuitWithoutSaving()
    {
        SharedState.IsQuitting = true;
    }

    private static bool IsToQuit()
    {
        if (_hasWindow && Display.TakeQuitRequest())
        {
            AskToQuit();
            if (IsReplaying)
            {
                return true;
            }

            if (HasUnsavedWork)
            {
                Display.AskToShowWindow();
            }
        }

        return SharedState.IsQuitting || (SharedState.IsQuitAsked && !HasUnsavedWork);
    }

    private static void WarnAboutUnsavedWork()
    {
        if (HasUnsavedWork && !SharedState.IsQuitting)
        {
            Log.Warning("The game ended with changes that weren't saved, so they're lost."u8);
        }
    }
}
