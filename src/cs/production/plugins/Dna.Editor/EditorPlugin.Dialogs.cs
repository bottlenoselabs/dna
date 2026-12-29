// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static readonly EditorUiButtonOptions DangerOptions = new() { Kind = EditorUiButtonKind.Danger };

    private static void OpenDestroyDialog(Entity entity)
    {
        State.EntityToDestroy = entity;
        State.IsDestroyDialogOpen = true;
    }

    private static void ShowDestroyDialog()
    {
        if (!State.EntityToDestroy.IsAlive || Multiplayer.IsClient)
        {
            State.IsDestroyDialogOpen = false;
        }

        if (!State.IsDestroyDialogOpen)
        {
            return;
        }

        State.Label.Clear();
        _ = State.Label.Append("Destroy "u8);
        EntityFields.Write(State.Label, State.EntityToDestroy);
        _ = State.Label.Append("?"u8);
        if (!EditorUi.BeginDialog(State.Label, ref State.IsDestroyDialogOpen))
        {
            return;
        }

        EditorUi.Text("Its components and its children are destroyed with it.\nThis can't be undone."u8, UiTextStyle.Body);
        if (EditorUi.DialogButton("Cancel"u8))
        {
            State.IsDestroyDialogOpen = false;
        }

        if (EditorUi.DialogButton("Destroy Entity"u8, DangerOptions))
        {
            State.EntityToDestroy.Destroy();
            State.IsDestroyDialogOpen = false;
        }

        EditorUi.EndDialog();
    }
}
