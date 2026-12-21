// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static readonly UiButtonOptions DangerOptions = new() { Kind = UiButtonKind.Danger };

    private static Entity _entityToDestroy;
    private static bool _isDestroyDialogOpen;

    private static void OpenDestroyDialog(Entity entity)
    {
        _entityToDestroy = entity;
        _isDestroyDialogOpen = true;
    }

    private static void ShowDestroyDialog()
    {
        if (!_entityToDestroy.IsAlive)
        {
            _isDestroyDialogOpen = false;
        }

        if (!_isDestroyDialogOpen)
        {
            return;
        }

        _label.Clear();
        _ = _label.Append("Destroy "u8);
        EntityFields.Write(_label, _entityToDestroy);
        _ = _label.Append("?"u8);
        if (!Ui.BeginDialog(_label.AsUtf8(), ref _isDestroyDialogOpen))
        {
            return;
        }

        Ui.Text("Its components and its children are destroyed with it.\nThis can't be undone."u8, UiTextStyle.Body);
        if (Ui.DialogButton("Cancel"u8))
        {
            _isDestroyDialogOpen = false;
        }

        if (Ui.DialogButton("Destroy Entity"u8, DangerOptions))
        {
            _entityToDestroy.Destroy();
            _isDestroyDialogOpen = false;
        }

        Ui.EndDialog();
    }
}
