// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct Workspace
{
    public GameRun GameRun;
    public FrameCapture Capture;
    public Chat Chat;
    public SoundDraft Sound;
    public SoundPlayer Player;
    public RecordingList Recordings;
    public PanelPlaces Panels;
    public bool IsQuitting;

    public readonly bool IsAlive => GameRun.IsAlive && Capture.IsAlive && Chat.IsAlive && Sound.IsAlive && Recordings.IsAlive;

    public readonly bool IsProgramRunning => GameRun.IsRunning || Chat.Program.IsAlive || Sound.IsBeingMade;

    public readonly bool CanPlay => !GameRun.ChosenProject.IsEmpty && !GameRun.IsRunning && !Sound.IsUsingAssetyard;

    public static Workspace Create()
    {
        return new Workspace
        {
            GameRun = GameRun.Create(),
            Capture = FrameCapture.Create(),
            Chat = Chat.Create(),
            Sound = SoundDraft.Create(),
            Player = SoundPlayer.Create(),
            Recordings = RecordingList.Create(),
            Panels = PanelPlaces.Create()
        };
    }

    public void Update()
    {
        GameRunFunctions.Update(ref GameRun);
        FrameCaptureFunctions.Update(ref Capture, ref GameRun);
        ChatFunctions.ReadAnswer(ref Chat);
        SoundDraftFunctions.Update(ref Sound, !GameRun.IsUsingAssetyard);
        Player.Update(ref Sound);
        RecordingListFunctions.Update(
            ref Recordings,
            GameRun,
            GameRun.ChosenProject);
    }

    public void Play()
    {
        if (Recordings.IsPlayRecorded)
        {
            GameRunFunctions.Record(ref GameRun, GameRun.ChosenProject);
        }
        else
        {
            GameRunFunctions.Start(
                ref GameRun,
                GameRun.ChosenProject,
                true);
        }
    }

    public void Destroy()
    {
        Recordings.Destroy();
        Player.Destroy();
        Sound.Destroy();
        Chat.Destroy();
        Capture.Destroy();
        GameRun.Destroy();
        this = default;
    }
}
