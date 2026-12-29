// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct Workspace
{
    public GameRun GameRun;
    public Chat Chat;
    public SoundDraft Sound;
    public SoundPlayer Player;
    public PanelPlace SoundPlace;
    public bool IsQuitting;

    public readonly bool IsAlive => GameRun.IsAlive && Chat.IsAlive && Sound.IsAlive;

    public readonly bool IsProgramRunning => GameRun.IsRunning || Chat.Program.IsAlive || Sound.IsBeingMade;

    public readonly bool CanPlay => !GameRun.ChosenProject.IsEmpty && !GameRun.IsRunning && !Sound.IsUsingAssetyard;

    public static Workspace Create()
    {
        return new Workspace
        {
            GameRun = GameRun.Create(),
            Chat = Chat.Create(),
            Sound = SoundDraft.Create(),
            Player = SoundPlayer.Create(),
            SoundPlace = PanelPlace.Create()
        };
    }

    public void Update()
    {
        GameRunFunctions.Update(ref GameRun);
        ChatFunctions.ReadAnswer(ref Chat);
        SoundDraftFunctions.Update(ref Sound, !GameRun.IsUsingAssetyard);
        Player.Update(ref Sound);
    }

    public void Destroy()
    {
        Player.Destroy();
        Sound.Destroy();
        Chat.Destroy();
        GameRun.Destroy();
        this = default;
    }
}
