AssetBrowser lists the project's assets with the raw file each one comes from, whether its cooked form is up to date, and when it was last swapped into the running game.

You provide `assets`, handle `onCook(ids)`, and pass `hotReload` with `onHotReload`. Optional: `path` for the folder trail, `platforms` and `platform` for the cook target, `selected` and `onSelect`, and `onDrop(files)` for importing raw files.

- An asset is `{ id, name, icon, raw, rawSize, cookedSize, state, progress, cookedAt, reloadedAt, justReloaded, error }`.
- **State** is always an icon and words: "Cooked", "Raw changed" (the raw file is newer than the cooked one), "Not cooked", "Cooking 42%", or the failure reason. Nothing is shown by colour alone.
- **Cook** turns a raw file into the form the game loads. Each row that needs it has a cook button; "Cook 3" in the header cooks everything that is stale, uncooked or failed. The button is disabled when there is nothing to do.
- **Hot reload** is a toggle. On: a changed raw file is cooked and swapped into the running game, the row reads "Reloaded just now" for 5 seconds, and its "Reloaded" time updates. Off: a changed asset is cooked when you ask and then reads "Waiting to reload" until you press "Reload N now", turn hot reload on, or run again. The footer always says which.
- Two more states exist for assets that cannot swap in right away: "Waiting to reload" and "Reloads on next run". Pass `onReload(ids)` to show the "Reload N now" button.
- A failed cook keeps the previous cooked asset in the game, shows the reason in the State column, and can be retried from the row. Saving a fixed raw file retries by itself.
- The header has two rows that wrap instead of squeezing: the folder trail with the cook controls, then the state filters with the text filter. Below about 800px the table scrolls sideways; columns never overlap.
- Filter chips appear only for states that exist right now. Each carries its count in its state's colour: `warning` for raw changed, `error` for failed, neutral for the rest.
- Rows can be dragged, as type `asset`, onto anything that accepts one: an `Autocomplete` with `dropType="asset"`, a `DropTarget`, the viewport. The text filter matches name, raw path and type.
- Dropping files on the list imports them as raw assets. Offer Import in the menu bar as well.
- Cooking never blocks the editor. The status bar's `HotReload` control reports reloads as they happen; for a long batch, also show a `ProgressBar` there.
