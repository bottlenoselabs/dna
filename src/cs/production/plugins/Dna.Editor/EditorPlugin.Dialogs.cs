// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static readonly UiButtonOptions DangerOptions = new() { Kind = UiButtonKind.Danger };

    private static void OpenDestroyDialog(Entity entity)
    {
        State.EntityToDestroy = entity;
        State.IsDestroyDialogOpen = true;
    }

    private static void ShowDestroyDialog()
    {
        if (!State.EntityToDestroy.IsAlive)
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
        if (!Ui.BeginDialog(State.Label.AsUtf8(), ref State.IsDestroyDialogOpen))
        {
            return;
        }

        Ui.Text("Its components and its children are destroyed with it.\nThis can't be undone."u8, UiTextStyle.Body);
        if (Ui.DialogButton("Cancel"u8))
        {
            State.IsDestroyDialogOpen = false;
        }

        if (Ui.DialogButton("Destroy Entity"u8, DangerOptions))
        {
            State.EntityToDestroy.Destroy();
            State.IsDestroyDialogOpen = false;
        }

        Ui.EndDialog();
    }
}
