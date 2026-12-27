# Meowly User Guide

Meowly is a launcher: on your desktop you have one or more **heads** (the *Launchers*); one click and its bar of apps and folders slides out of the cat.

## Getting started
1. Start `Meowly.exe`: the head appears, plus an icon in the notification area.
2. **Click** the head: the bar comes out from below, from the tail, and stretches to the right. Click again to close it.
3. **Drag** the head wherever you like: the bar follows, and Meowly remembers where you put it. Every Launcher remembers its own position.
4. **Right-click** the head: settings, about, exit.
5. The tray icon has an entry for each Launcher.

## Several Launchers
**Right-click an icon → Settings** opens Settings → Launchers directly, with that launcher selected. While Settings is open every icon shows its **number** (the one in the list), highlighted for the selected launcher, and it blinks when you pick it from the list.

In **Settings → Launchers** you create, rename and delete Launchers. Each one has its own **type**, its own **Look** (the graphic skin) and its own position. There are two types: **Files** (large icons only: programs, shortcuts, documents) and **Folders** (two-row columns with icon and name). A launcher only accepts its own type. **The type is chosen when you create the launcher ("New…") and cannot be changed afterwards**: to get the other type, create a new launcher. Folders launchers are **horizontal only**; vertical is available only for files launchers. To stay organised just create more launchers: there are no groups. Opening a Launcher closes the others.

**Where are my Launchers?** In the middle column of Settings → Launchers, at the bottom, pick the **monitor** and the **X / Y** coordinates (pixels from the top-left corner of the monitor) of each Launcher, then *Apply*. **Locate** makes the selected Launcher's icon blink, **Locate all** those of all of them. An icon can never leave the desktop area.

## Selecting several Launchers together
**Ctrl+click** a head to select it (a coloured outline appears); Ctrl+click again to deselect. Dragging a selected head **moves all** selected ones, and a click on a selected head **opens (or closes) all** the selected bars. Clicking a head that is not selected clears the selection. The desktop's own selection rectangle does not work on Launchers: it belongs to File Explorer.

## Adding apps and folders
- **Drag them** from File Explorer or the Desktop onto the bar, several at once if you like: they land where you drop them (or at the end). A files launcher only accepts files, a folders launcher only folders.
- Or use the **+** at the end of the bar → *Add file / app* or *Add folder*.
- `.exe` files, `.lnk` shortcuts and folders all work. A red **!** dot means the path no longer exists.

## Arrows and "+"
- If there are more items than fit, two **arrows** appear next to the head: each click scrolls by one **page**: exactly N icons, N = the visible ones, without repeating the last one on the next page (the last page stops at the end). If the skin has them, **page dots** appear (filled = current page, empty = the others): click one to jump to that page. Hold the arrows to repeat (the mouse wheel works too). Settings → Application → *Arrow scrolling* sets a fixed number of icons per click (0 = one page).
- The **+** adds files (or folders, or the **contents** of a folder: first level only, re-read every time the bar opens).
- In files launchers the item name is shown in the tooltip when you hover.

## Multiple selection
**Ctrl+click** adds or removes an icon from the selection, **Shift+click** selects a range. Then drag the selection somewhere else on the bar, or right-click to delete it. A plain click starts the app.

## Icons
Right-click an icon: start, edit (name, arguments, working folder, custom icon, **run as administrator**), show in Explorer, move, delete (with confirmation). Hover a truncated name to read it in full.

### Missing items (uninstalled program, moved or deleted file or folder)
If an icon's target no longer exists, the icon turns **gray and faded** with a small red "no entry" mark at the bottom right, and the tooltip adds the path that was not found. A click **launches nothing**: it opens "Edit item" so you can fix the path (once you do, everything is back to normal). Right-click (edit, delete), drag to reorder and selection still work; "Launch" and "Show in Explorer" are disabled. In Settings the item is marked "not found". The check is repeated every time the bar opens and when you close Settings, so if you put the file back or reconnect the drive the icon returns to normal by itself. Paths on **network drives, USB or optical drives** are checked in the background so the bar never freezes; until the result is known the item is assumed to be present, and its look updates as soon as the check finishes.


## Settings
They open from the right-click menu on the icon (or from the tray). Windows can be **resized** and columns widen by dragging the **dividers**: Meowly remembers the sizes.
- **Launchers**, three columns. On the left the **list** of launchers (▲ ▼ for the order, New, Rename, Delete). In the middle the **settings of the selected launcher**: Look (skin), Orientation (locked to Horizontal for folders), quick search, icon size and spacing (files) and the **Position**: monitor, X and Y, *Apply*, *Center* (in the middle of the chosen screen), *Locate* and *Locate all* (they make the icons blink). On the right the launcher's **items**: edit, delete, reorder (▲ ▼), add files, folders, contents or separators.
- **Skins**: the list of all skins (built-in and imported) with a full-size preview (head, body and, beside the head, arrows, add and search if the skin has them). **Use for "launcher name"** (or double-click the skin) applies it to the selected launcher; **Import from folder…**, **Import from zip…** or dropping a folder or a zip on the area adds a skin you received from someone else. The zip can contain the files directly (`skin.json` and the images) or a single folder holding them: both work; for a folder, choose the one that contains `skin.json`. If the folder has the same name as a skin already in the app, the new one is saved with a number added (e.g. `capy-2`) and you are told; the **displayed name** must be unique too (max 64 characters): if it is already taken the skin is called e.g. "Capy 2", and you are told. **Export to zip…** creates the zip of a skin to share; **Remove** deletes an imported skin (built-in ones stay); the default skin is marked "(default)" after its name, and a test skin (`"test": true` in its `skin.json`) is marked "(test)"; **Open themes folder** shows where they are copied (`%APPDATA%\Meowly\themes`). Imported skins survive a restart and are included in backups.
- **Application** (two columns: language, theme and behavior on the left; scrolling and dividers on the right): **theme** (like the system, light, dark: changes immediately), **language** (automatic, Italiano, English: changes immediately), **scrolling and tooltips** (arrow repeat speed, steps per wheel notch, tooltip delay), start with Windows, tray icon, close the bar after launching, **launchers always on top**, opening a bar closes the others, and the look of the **dividers** between window columns (visible yes/no, width, opacity, color: see "Dividers, separators and thin lines").
- **Data & backup**: export/import the configuration, open the data folder, restore defaults, **backup and restore** (see below).
- **?**: about Meowly (version, credits) and the button **Read the user manual**, which opens this guide inside the app.

## Dividers, separators and thin lines: three different things
- **Dividers** (Settings → Application): the thin bars **between the columns of Meowly's windows** (the Settings window), the ones you drag to widen a column. They can be hidden or changed in thickness, opacity and color. They have nothing to do with the launcher bars.
- **Skin editor** (Ctrl+Shift+E in Settings, for skin authors): if you have unsaved changes, you are asked before switching skin, closing the editor or quitting Meowly: **Save**, **Don't save** or **Cancel**.
  In the composition preview you can pick several elements (Ctrl/Shift+click, or Shift+drag on the background; Ctrl+A = all) and move them together; snapping shows pink guide lines when sides or centres line up (hold Alt to turn it off); the buttons above the preview align and distribute the selection. Arrow keys = 1 px, Shift = 10, Ctrl+Shift = 50. Buttons follow the body when you move it.
  **Body cuts**: in the cuts chart the **green lines with the triangle on top** are the start and end of the repeated section; the end of the first part (gold) and the start of the tail (magenta) have the triangle **below**. With "Link the cuts" only two lines remain. In number fields Ctrl+Shift+arrow = ×100.
  **Pet** (hidden type, unlocked with Ctrl+Shift+E): with no images of its own it shows the real body; hovering shows a **handle** past the tail: drag it to lengthen or shorten the body and test cuts and repetitions. The length is remembered.
- **Separators** (files launchers): items you add yourself with "Add separator", to split icons into groups; they are a vertical line inside the bar.
- **Folder thin lines** (folders launchers): the thin lines between one entry and the next and between one column and the next. The skin decides them (`separators.*`). The skin can also give each entry a **colored background** (`folders.background`).

## Opening directions
The bar comes out on the right side by itself. A **horizontal** launcher opens to the right, or to the left if the head is in the right half of the monitor. A **vertical** one (files launchers only) opens downwards, or upwards if the head is in the lower half. The orientation is chosen per files launcher in Settings → Launchers; folders launchers are always horizontal. Head and body change image with the direction (the skin can have its own for each).

## Names in folders launchers
In a folders launcher every item always shows icon and name (it can't be turned off); in files launchers there are only icons, and the name is in the tooltip.

## Importing a list
**Settings → Data & backup → Import…** and pick a Meowly file. Then choose:
- **Append**: the file's Launchers are added to the ones you have.
- **Replace**: the current Launchers are deleted and replaced by those in the file.
"Are you sure?" always follows, and a backup is made first.

From the command line: `Meowly.exe --import file.json` (replaces) or `Meowly.exe --import file.json --append` (appends).

## Quick search
If the skin has the field, above the bar (after the arrows) there is a field: click and type, the bar shows only the items containing the text. **Enter** starts the first result, **Esc** clears, the **X** empties it. The field is always horizontal, even in vertical bars. It can be turned off per launcher in Settings → Launchers → "Quick search enabled".

## Backup and restore
**Settings → Data & backup → Backup and restore.**
- **Create backup…**: saves a single `.zip` file with everything: launchers, items, preferences (language, theme…) and imported themes. Do it before changing PC or reinstalling.
- **Restore backup…**: picks a Meowly `.zip` and **replaces everything** (after "Are you sure?"). It first saves a copy of the current configuration in `%APPDATA%\Meowly` (`config.json.backup-…`).
- Imported themes come back to `%APPDATA%\Meowly\themes` and stay after a restart.
- Careful: app and folder paths are those of the old PC; the ones that don't exist on the new one show up as "not found".

## Where is my data
`%APPDATA%\Meowly\config.json` (settings) and `%LOCALAPPDATA%\Meowly\iconcache` (icon cache, safe to delete). Themes restored from a backup are in `%APPDATA%\Meowly\themes`.

## Common problems
- *I can't see the head*: choose the Launcher from the tray; if the configuration is damaged, Settings → Data & backup → Restore defaults.
- *An app won't start*: check the path with Edit; some apps need administrator rights (tick the box).
- *Too many items*: the bar scrolls horizontally with the mouse wheel or the arrows.
- *Windows warns about an unknown publisher*: the exe is not yet signed with a distribution certificate; only download Meowly from a source you trust.

## Startup and opening
- At startup the Meowly logo appears briefly in the middle of the screen, then fades out.
- The bar opens with an animation: the body widens from the head to both sides, and closes the other way round.

## Other features
- **Separators**: in a files launcher, from the bar's "+" button (or from Settings) choose "Add a separator". Move it by dragging like an icon; right-click to delete it.
- **Folders whose contents you show**: Edit on the item lets you exclude extensions (e.g. `.ini;.db`) or names (e.g. `~*`), show hidden files and choose the order (name, date, type). The contents stay those of the real folder: they can't be reordered by hand.
- **Orientation**: in Settings → Launchers choose "Horizontal" or "Vertical" for each files launcher. In vertical mode the bar goes down if the icon is in the upper half of the screen, up if it is in the lower half. For folders launchers the choice is locked to "Horizontal" (hover the field to see why).
- **Shortcuts**: .lnk files open as in File Explorer.
- **Reordering**: drag icons (even several selected) to change their order; with ▲/▼ in Settings you do the same.
