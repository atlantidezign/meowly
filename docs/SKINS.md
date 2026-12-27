# Creating a skin (guide for skin creators)

> Quick index: **files and folder** (below) · **`skin.json` numbers** (table) · **opening directions** · **search** · **parameters editor** (Ctrl+Shift+E in Settings: images, composition, cuts, text, completeness check) · **importing and exporting themes** (Settings → Skin) without rebuilding. The seven base images are mandatory: head, body, arrow toward the head, arrow toward the tail, "+", search field and search X.

> **Gallery in the README:** after adding or renaming a skin (or changing `categories`) run `python tools/gen_skins_table.py` to update the skins table in `README.md` (`--check` only verifies).


A skin is a folder `assets/skin/<name>/` (in the project root: the app embeds it from there, just rebuild; subfolders like `_wip` are not included) with `head.png`, `body.png`, `skin.json` and the button images. The app does not cut anything by hand: it crops the images by itself at startup using the numbers in `skin.json`.

1. **`head.png`** – the head (draggable icon), transparent background, glow included in the image with enough transparent margin.
2. **`body.png`** – the whole body, long, same height along its whole length, with the start part on the left and the tail on the right. The glow is included.
3. **`skin.json`** – the numbers (image px, unless stated otherwise):

| Field | Meaning |
|---|---|
| `scale` | screen units per image pixel (0.24: a 1000 px image becomes 240 units, and at 150% Windows enlarges it by itself) |
| `body.capLeft`, `body.capRight` | how many px of start and tail are never repeated |
| `body.tileFrom`, `body.tileTo` | the central stretch repeated mirrored to lengthen the bar (choose a stretch without unique details) |
| `body.offsetX`, `body.offsetY` | where the top-left corner of the body sits relative to the head (head px): adjusts the overlap and the relative height |
| `body.content.left/right/top/bottom` | margins within which the icons sit |
| `item.*` | `fontFamily`, `textColor`, `accent` (highlight colour). The tooltip delay is no longer part of the skin (Settings → General); an old `tooltipDelayMs` is ignored (the included skins no longer have it) |
| `files.*` | **files** launchers: `glow` (luminous halo around the icons: `enabled` (default `false`), `color` (default `#000000`, black), `size` width in px 0-60 (10), `alpha` opacity 0-1 (0.8)); `paddingLeft` (extra space, px, between the head zone and the first icon); `iconPercent` (icon height as % of the useful band, 100 = the maximum), `padding` (margin around the icon in the highlighted box). The user can still reduce icons per launcher |
| `folders.*` | **folders** launchers: `background` (background behind each item, i.e. the little box with icon and name: `enabled` (default `false`), `color` (default `#000000`), `alpha` 0-1 (default 0.18); the item under the mouse or selected uses the highlight colour); `paddingLeft` (as above); `rows` (rows per column, 2), `iconPercent` (icon as % of the row height), `fontSize`, `bold`, `maxNameWidth` (beyond it the name is truncated), `iconNameGap`, `columnGap`, `rowGap` (units, not px) |
| `separators.horizontal/vertical` | thin lines **inside the bar** between elements (they are not the window "dividers", see the user guide): `enabled`, `color`, `alpha` (0-1), `thickness`, `inset`. The horizontal one exists only in columns with two elements, the vertical one only between one column and the next |
| `scroll.left`, `scroll.right`, `add` | graphic buttons: `file` (png in the skin folder), `x`, `y` in image px. `x` is measured from the **centre of the first icon** toward the tail (negative = toward the head), so buttons follow the content whatever the layout; `y` from the top edge of the body, negative = above the body. On the left they mirror themselves. Arrow repeat and wheel steps per notch are no longer part of the skin: they are user preferences (Settings → General); the old `scroll.repeatMs` and `scroll.wheelLines` in `skin.json` are ignored. |

The **useful band** is the body height minus `content.top` and `content.bottom`: everything else is space for the content, and the layouts (large icons, two rows...) adapt to it. Scrolling behaves like the system one (wheel = 3 rows, arrow = 1 row, holding repeats) but the "row" is the base module, i.e. the width of an icon (or of a column): it always stops on a multiple, with a short animation, and the bar always shows a whole number of icons. Arrows appear only if the bar has to scroll and dim at the end of travel (transparency). Above and below the body the bar window widens by itself to contain the buttons.

### Optional assets (not yet used)
For each of the three buttons you can add the states `*_hover.png`, `*_pressed.png`, and for the arrows `*_disabled.png`. If they are missing the normal image is used (disabled = transparency).

To make it available just create the folder and rebuild: skins are found automatically (every folder in `assets/skin` with a `skin.json`). The displayed name is the `name` field of the json. **Name rules** (they apply to the editor, to import and to restored themes): not empty, at most **64 characters**, **unique** among all built-in and imported skins (upper and lower case count the same). The **folder** (the internal id) is also unique: a folder cannot exist twice, and import adds `-2`, `-3`… if the id is already taken. Skins are chosen per launcher in Settings → Launcher → Look.

Tips: work at least at 3-5 times the displayed size (sharpness at 150-300%); the height of the useful band (height − `top` − `bottom`, times `scale`) is the space for the content (about 44 units with the default settings).


## Opening to the left
If the icon is in the right half of its monitor, the bar opens to the left: the body is mirrored, the icons are not. The offsets are the right-hand ones, but they can be made explicit (useful if the head is not symmetrical) with `body.offsetXLeft` (distance of the body's right edge from the head's right edge) and `body.offsetYLeft`. If missing, `offsetX` and `offsetY` apply. **Mirror rule:** the same number gives the same mirrored drawing (100 to the right of the head toward the right = 100 to the left toward the left), because `offsetX` is measured from the left edge of the head and `offsetXLeft` from the right edge. `content`, `paddingLeft`, `add` and the search field (x, y, space for the X) also follow the rule. Intended exceptions: the two scroll arrows (if the `left` block has no x/y for them, the block is mirrored but each arrow stays on its own side) and the order of icons and columns, which is not reversed. "Copy ▾" converts `offsetX/offsetY` ↔ `offsetXLeft/offsetYLeft` by itself.

## How to choose the cut points of body.png

The bar is made of three parts: `capLeft` (left part, never repeated), a central stretch `tileFrom`..`tileTo` (repeated mirrored as many times as needed) and `capRight` (right part, never repeated).

Rules:
- Everything unique (paws, tail, ears, details) must be in the caps, never in the repeated stretch.
- The repeated stretch must be a "smooth" area (only fur/uniform colour).
- `capLeft = tileFrom` and `capRight = image width − tileTo`.
- `tileTo` cannot exceed the image width.
- `content.left/right` must leave the paws/tail free.

To avoid visible seams:
- Choose `tileFrom` and `tileTo` in an area where the fur/texture **has no sharp directions** (no oblique tufts, reflections, shadows, lines): the stretch is repeated **mirrored**, so at every joint the details are reflected and a sharp direction forms a clearly visible "V" or ridge.
- Make the cuts coincide with pixel columns similar to each other (same colour and same transparency along the whole height): check that the `tileFrom` column and the `tileTo−1` column look the same, and that `capLeft`/`capRight` do not fall on a detail.
- Keep `tileTo ≤ width − capRight` (no overlap between stretch and tail) and `capLeft ≤ tileFrom`.
- If the body is semi-transparent (shadows, soft fur at the edges) avoid cuts where the alpha changes abruptly.
- If the skin is very small (low `scale`, e.g. 0.225) the joints are still clean: since 1.0.0 the body is assembled at the original resolution and scaled once.

Current values (405 px high images): Tricy 2744 px (tile 560–2150), Corgy 2742 px (tile 520–2150), Capy 2080 px (tile 480–1700). Values computed automatically by looking for the area without details: tune them by eye.

## Separators and extra rows (3.1)
- `files.separatorWidth`: width of the separator element in files launchers (default 14). The line uses `separators.vertical` (in vertical, `separators.horizontal`).
- `folders.textScale` and `folders.spaceScale` (multipliers, default 1 = unchanged, allowed 0.05–5; at 1 the key disappears from skin.json): `textScale` scales the folders text (font size `fontSize`, maximum name width `maxNameWidth`, icon-name gap `iconNameGap`); `spaceScale` scales the gaps (`columnGap`, `rowGap`) and the folders separator lines (thickness and `inset` of `separators.*`, only in folders launchers). Icons follow the row height. `folders.paddingLeft` stays in body pixels (follows `body.scale`). Editor: Folders tab, sliders "Scale of spaces and lines" and "Text scale".
- `folders.itemHeight` (row height of the one-column folders layout in vertical) was **removed from the code on 23 Dec**: if it appears in a skin.json it is ignored.

## Opening directions (declarative logic)
The bar can open in four directions; the direction is decided by the head's position on the monitor:
| Direction | When | Where it is declared |
|---|---|---|
| left to right (base) | horizontal launcher, head in the left half | top-level keys |
| right to left | horizontal, head in the right half | `left` block |
| top to bottom | vertical, head in the upper half | `down` block |
| bottom to top | vertical, head in the lower half | `up` block |

**No searching for files by name**: each direction explicitly declares its images, and for which direction they are drawn (`drawn`). For now the four directions point to the same files, drawn "left to right":
```json
"body":  { "file": "body.png", "drawn": "right", ... },
"scroll": { "left": { "file": "button_left.png", "drawn": "right", ... }, "right": { ... } },
"add":   { "file": "button_add.png", "drawn": "right", ... },
"head":  { "file": "head.png" },
"down": {
  "head": { "file": "head.png" },
  "body": { "file": "body.png", "drawn": "right" },
  "scroll": { "left": { "file": "button_left.png", "drawn": "right" }, "right": { "file": "button_right.png", "drawn": "right" } },
  "add": { "file": "button_add.png", "drawn": "right" }
}
```
`drawn` can be `right` (head on the left, tail on the right), `left` (head on the right), `down` (head at the top, tail at the bottom) or `up` (head at the bottom). If it equals the opening direction the image is used as is; if different it is brought to the right direction: **mirror** when the two directions are on the same axis (right↔left, up↔down) and **90° rotation** when they are on different axes. Examples: `drawn: "right"` used for `down` rotates by +90°, for `up` by -90°, for `left` it is mirrored. To use artwork drawn specifically, write its file in the direction block: `"down": { "body": { "file": "down_body.png" } }` (without `drawn` it is understood as drawn for that direction). Body, arrows and "+" follow the rule; the head is used as is (always upright) unless it also declares `head.drawn`: then it follows the same rule (without the bar's box). If a declared file does not exist the base file is used.

**Up/down arrows.** In vertical the `scroll.left` (toward the head) and `scroll.right` (toward the tail) arrows become up/down because they rotate like the body. To use arrows drawn specifically, declare the right files in the `down` or `up` block: for example `"down": { "scroll": { "left": { "file": "button_up.png", "drawn": "down" }, "right": { "file": "button_down.png", "drawn": "down" } } }` (toward the head = up, toward the tail = down, images drawn upright as you see them in the bar going down). The same goes for `add` and for `left`.

Note: buttons declared `drawn: "right"` and used on the left are mirrored (the "toward the head" arrow thus points toward the head); to avoid mirroring them declare them `drawn: "left"`.

**Numbers.** A `left`, `down` or `up` block has the same structure as skin.json and overrides only the keys you write (body, content, buttons, `files`, `folders`, `separators`...). Measures are given looking at the image (already mirrored/rotated as above) so that the head is on the LEFT: `capLeft` = the part on the head side, `capRight` = the tail, `tileFrom/tileTo` = repeated stretch in the bar's direction, `content.left/right` = toward the head / toward the tail; `content.top/bottom` = the two sides in the rotated image. The offsets of arrows and "+" (`scroll.left/right.x|y`, `add.x|y`) use the same frame: x along the bar from the centre of the first icon, y from the body edge (negative = "above" in the rotated frame).

**Position relative to the head.**
- Horizontal: `body.offsetX/offsetY` (base) and, on the left, `offsetXLeft/offsetYLeft` (in the `left` block just write `body.offsetX/offsetY`): distance of the body from the edge of the head it comes out of.
- Vertical (`down` and `up` blocks): `along` = distance of the body from the edge of the head it comes out of (top for `down`, bottom for `up`; if absent it equals `body.offsetX`); `across` = distance of the body's left edge from the head's left edge (if absent the body is centred on the head).

Example (only the downward block, with its own body):
```json
"down": {
  "along": 200,
  "body": { "capLeft": 420, "capRight": 380, "tileFrom": 420, "tileTo": 1800,
            "content": { "left": 300, "right": 300, "top": 90, "bottom": 90 } },
  "folders": { "paddingLeft": 20 }
}
```
For vertical launchers, in order of overlay: base, then an optional `vertical` block (common to up and down), then `down`/`up`. Each block has its own numbers and does not inherit from the other direction.

## Parameters editor (tool for those who prepare skins)
**Layout**: on the left the list of sections (Look: Images, Head, Body, Margins · Positions: Buttons, Search · Layout: Files, Folders · then, after a line, Content: Text, Lines, Mode), in the centre the fields of the section, on the right the preview (head+body+buttons composition; in the Body section the cuts preview). The dividers between columns can be dragged; the window can be resized.

In Settings press **Ctrl+Shift+E**: the editor opens with the numbers of the selected launcher's skin (body, content, folders, buttons, text and lines). The "Direction" menu chooses which direction to edit: "base" or one of the other three, where every empty field inherits the base value. You see the effect only on the direction the launcher is currently in (move the head to the other half of the monitor to see the others). Every change is visible immediately; up/down arrow (or the +/− buttons) changes the value (Shift = ×10). Every field has a minimum and a maximum (also when typing or pasting) and is never left empty: emptying it returns to the direction's base value or the default, and the key disappears from the json. "Save to skin.json" writes the file found by climbing up from the executable's folder (`assets/skin/<name>`), or asks where; keys you do not touch stay as they are. Below the Skin/Direction row there is the **Name** field: it changes only the `name` field (the displayed name), never the folder. It is applied with Enter or on leaving the field; if the name is empty, longer than 64 characters (the field accepts no more, even when pasting: pasted text is truncated and it tells you) or already used by another skin, it is **not applied**: a red card appears in the notifications panel and the field returns to the last valid name. "Save to skin.json" refuses to save an invalid name. It also applies to built-in skins (the name is written in their `skin.json` on disk and the exe receives it at the next build). "Copy JSON" puts the json on the clipboard. Images (.png) are not drawn here, but chosen in the Images tab; the built-in skin updates at the next build. The window is **resizable** and has three columns (resizable with the dividers, the sizes are remembered): on the left the **section list** in groups (at the top, in grey italics, the chosen direction; then LOOK: Images, Head, Body, Margins; POSITIONS: Buttons, Search; LAYOUT: Files, Folders; a line; CONTENT: Text, Lines, Mode). Everything between the direction name and the line depends on the chosen direction; below the line (Text, Lines and the Mode tab with files glow and item background) the values are style ones, the same for all directions; in the centre the fields of the chosen section, on the right the preview. Changing skin or direction you stay on the section you are in. Each section opens with a short explanation (at most 2 lines) and, where the fields are split into groups, with an explanation line for each group.

## Placeholder images of the "default" skin
The `default` skin already contains all the possible images, copied from the base ones and already brought to the right direction (mirrored or rotated), with the name the json expects. You can replace them with the real artwork keeping the same name, without touching `skin.json`:

| Direction | Head | Body | Arrows | + button | Search: field, X |
|---|---|---|---|---|---|
| left to right (base) | `head.png` | `body.png` | `button_left.png`, `button_right.png` | `button_add.png` | `search_field.png`, `search_clear.png` |
| right to left | `left_head.png` | `left_body.png` | `left_button_left.png`, `left_button_right.png` | `left_button_add.png` | `left_search_field.png`, `left_search_clear.png` |
| top to bottom | `down_head.png` | `down_body.png` | `down_button_left.png`, `down_button_right.png` | `down_button_add.png` | `down_search_field.png`, `down_search_clear.png` (upright) |
| bottom to top | `up_head.png` | `up_body.png` | `up_button_left.png`, `up_button_right.png` | `up_button_add.png` | `up_search_field.png`, `up_search_clear.png` (upright) |

Images must be drawn for their own direction (`drawn` = that direction in the json): the `left_` bar with the head on the right, the `down_` one with the head at the top and the tail at the bottom, the `up_` one with the head at the bottom. The `left`/`right` arrows are always "toward the head" / "toward the tail" (for example in `down_` the first points up). Heads stay upright in all directions. The cut measures (`capLeft`, `tileFrom`...) are the base ones until you write numbers of your own in the direction block.

## Quick search (3.2)
A field above the bar, after the arrows, that filters the elements as you type (by name or file name; **Enter** launches the first result, **Esc** clears, the **X** empties). Clicking in the field makes the bar activatable to receive the keyboard; as soon as it loses focus it goes back as it was. When the bar closes the filter resets. **The field is always horizontal with upright text, even in vertical bars** (it does not rotate): in the `down`/`up` directions its images are upright like the base one (`drawn` does not matter) and `x`/`y` stay in the bar's frame (X along the bar, Y from the body's top edge; negative Y = sideways, to the right for `down`, to the left for `up`): in the placeholder the field sits beside the bar, the X inside the field.
The skin declares it with the `search` block (like the buttons, for each direction, with `drawn`):
```json
"search": {
  "field": { "file": "search_field.png", "x": 160, "y": -57, "drawn": "right" },
  "clear": { "file": "search_clear.png", "x": 586, "y": -35, "drawn": "right" },
  "fontSize": 13, "paddingLeft": 40, "paddingRight": 150, "textColor": ""
}
```
- `x` / `y`: as for the arrows (X from the centre of the first icon toward the tail, Y from the body's top edge, image px). For the field and the X they apply per direction in its own block (`left`, `down`, `up`); the field and the X mirror/rotate by themselves.
- `paddingLeft` / `paddingRight`: space (field image px) between the edge and the text; on the right room is needed for the X. In mirrored directions (`left`) the two measures swap by themselves.
- `textColor`: empty = `item.textColor`. A field as tall as the buttons and wider (the placeholder is 560×154 px, the X 110×110).
- **Without a field image the skin has no search** (no field drawn in code). For each launcher it can be turned off (Settings, Launcher tab: "Quick search enabled", default yes).
- `default` placeholders (8 files): `search_field.png`, `search_clear.png`, `left_search_field.png`, `left_search_clear.png`, `down_search_field.png`, `down_search_clear.png`, `up_search_field.png`, `up_search_clear.png` (replaceable with the same name; in `down_`/`up_` they are upright).

## Dot pagination (`pages`)
With **paged** scrolling (`general.arrowItems = 0`, the default) the arrows scroll by N whole icons (N = the visible ones) without repeating the last one on the next page; the last page stops at the end of travel. If there is more than one page a row of dots appears: **filled = current page, empty = the others**; a click on a dot jumps to that page (animated) and the row follows arrows, wheel and any other movement. With `arrowItems > 0` (scrolling by N icons) the dots do not appear.
```json
"pages": {
  "enabled": true,
  "on":  { "file": "pagination_on.png",  "drawn": "right" },
  "off": { "file": "pagination_off.png", "drawn": "right" },
  "x": 564, "y": -60, "spacing": 30, "scale": 1, "size": 40, "maxDots": 9
}
```
- `on` / `off`: images of the filled / empty dot (optional; if only `on` exists, the empty one is the same drawing at 60% opacity: internal constant `Skin.PageOffAlpha`, not changeable from json or the UI; same rules as `drawn` and the `left`/`down`/`up` blocks of the buttons, and they rotate like the arrows in vertical bars). **Without images** the dots are drawn (filled circle / outline) with the `item.accent` colour, with diameter `size`.
- `x` / `y`: top-left corner of the **first** dot, with the button rules (X from the centre of the first icon toward the tail, Y from the body's top edge, image px); the others follow toward the tail. In bars that open to the left the row mirrors like the "+".
- `spacing`: gap between two dots (image px); `scale`: multiplier of the sizes (images and drawn dots, 1 = unchanged); `size`: diameter of the drawn dots; `enabled: false` hides the pagination.
- `maxDots` (2-50, default 9): with more pages a window of `maxDots` dots appears that follows the current page.
- When the mouse passes over it a dot grows by 30% (internal constant `DotHoverScale` in `BarWindow`, not configurable).
- Each dot sits in a cell as large as the larger of `on` and `off`, centred, so the step does not change when the page changes.
- `default` placeholders: `pagination_on.png` / `pagination_off.png` and the per-direction copies `left_`, `down_`, `up_` (declared in the base and direction `pages` blocks). `item.accent` is in the `item` block of skin.json (together with `fontFamily` and `textColor`).
- Editor: "Images" tab (two rows) and "Buttons" tab (x, y, spacing, scale, diameter, maximum, "Show the dots" checkbox); the first dot is draggable in the composition preview like the other buttons (light-blue placeholder).

### Missing, empty or zero values
Loading `skin.json` never errors because of a wrong value: `null`, text in place of a number and empty fields return to the default; numbers at 0, negative or huge are brought into a safe range (for example `scale` 0.02–2, `folders.rows` 1–8, `iconPercent` 10–100, `search.fontSize` 6–80). A skin with missing or damaged images gives way to `default` (in the editor, by contrast, the error is visible). In the editor a numeric field left empty removes the key (= default or base value).

### Different positions per direction
All buttons (arrows, "+", field, X) accept `x`/`y` in the direction block and these replace the base ones. On the left the **arrows** have a historical rule: if the `left` block gives them no `x`/`y`, the two arrows mirror **together** (keeping the same order); as soon as the `left` block gives an arrow `x`/`y`, **each arrow mirrors on its own** (X measured from the edge on the head side). Dragging an arrow in the editor in the "left" direction the switch happens by itself, keeping the arrows where they are.

## Importing, exporting and removing skins (for all users)
In **Settings → Skin** (the editor is not needed): the **Import from folder…** and **Import from zip…** buttons, or dragging a folder or zip onto the dedicated area, add a skin to the list without rebuilding. **Export to zip…** creates the zip of a skin (built-in or imported) to share with others: whoever receives it imports it the same way. For a skin exported from a built-in one the suggested name is `<id>-copy.zip` (the zip or folder name becomes the internal id; if it coincides with a built-in skin's the new skin gets another id by itself, see below).
- **What is accepted.** The theme is a folder (or a zip) with `skin.json` and the `.png` files it declares, all beside `skin.json`: subfolders (also `_wip`) are ignored. **Zip**: both forms work, files directly in the zip root (`skin.json`, `head.png`, …) **or** inside a single folder (`my-theme/skin.json`, …, as "Extract all" or "Send to → Compressed folder" does it); the shallowest `skin.json` decides where the files are. **Folder**: choose the folder that contains `skin.json`; if you instead choose a folder that contains a single subfolder with `skin.json` inside, that subfolder is used.
- At least the declared head and body files are needed (the other mandatory images are then reported by the editor, "Problems"); the displayed name comes from the `name` field (or from the folder/zip name if `name` is empty). The name must be unique and at most 64 characters: if it is not, import does not fail but adapts it (cuts to 64, adds " 2", " 3"… if already used, also by a built-in skin) and a message says what the skin is now called. The folder or zip name only serves for the internal id (folder in `%APPDATA%\Meowly\themes`).
- **Names already used.** If the id coincides with a built-in skin (`default`, `capy`, `corgy`, `tricy`, …) import **no longer fails**: the new skin is saved with `-2` (then `-3`…) and a message says so. If it coincides with an already imported theme you are asked whether to overwrite it; answering No saves it as `name-2`.
- **Error messages** (all say what to do): no `skin.json` in the zip or folder; invalid or damaged zip; invalid `skin.json` (with the point of the error); declared files missing (named one by one); head or body images unreadable.
- The theme is **copied to `%APPDATA%\Meowly\themes\<name>`** and stays after restart (and in backups). If an imported theme with the same name already exists, you are asked whether to overwrite it; a built-in skin is never overwritten. The **"Remove"** button (Settings → Skin, active only for imported skins) removes it, after confirmation: a launcher that used it goes back to the `default` skin. To distribute it with the app, instead, it must be put in `assets/skin/<name>/` and rebuilt.

**Test skins (`"test": true`)**: a skin that lives in `assets/skin/<name>/` ends up in the exe and is "built-in" (it cannot be removed from the app: to remove it delete the folder and rebuild). If it is only a graphics test, add the optional key `"test": true` to `skin.json`: in Settings → Skin it appears with "(test)" after the name and, instead of "built-in", with "test (non-base)". Without the key (or with `false`) it is a normal skin. The default skin (folder `default`, the one for new launchers and the fallback) is marked "(default)" after its name (the `name` of skin.json) in the list and in the combos.
- It can be edited with the editor like the other skins (imported files are kept in memory). **"Save to skin.json"** on an imported theme updates its copy in `%APPDATA%\Meowly\themes\<name>`; the original folder or zip is no longer touched.

## Unsaved changes (editor)
If you modified a skin and did not save it, before **changing skin** in the combo, **closing the editor**, **quitting Meowly** (Exit from the tray or the icon menu) or shutting down Windows a warning appears with three choices: **Save** (like "Save to skin.json"), **Don't save** (changes are discarded) or **Cancel** (nothing happens and you stay where you are). "Undo changes" and "⟳" discard changes by themselves, without asking.

## Copying between directions and notifications (editor)
- **Copy ▾** (at the top, beside the "Direction" menu): "Copy this direction to…" (one direction or all the others) and "Take from…" (brings into the current direction everything from another). It asks for confirmation, also copies files and "drawn for" of the images, does not save to disk: "Undo changes" brings everything back as it was.
- **Notifications**: at the top right cards appear with a coloured border and a ✕. **Green** = done (saved, copied…), **yellow** = warning (value corrected by itself, files no longer present after ⟳): they disappear after about 5 seconds. **Red** = error (invalid value, save failed): it stays until you close it with ✕ (or until the cause disappears, for invalid values). The bottom line remains for hints.

## Cuts preview (editor, "Body" tab)
In the **centre column**, at the top of the **Body** section (the right column always shows the head+body composition), the editor shows the body of the chosen direction (as the bar uses it, with the head on the left) with movable cut lines:
- **Two green lines** ("Link the cuts" mode, on by default when `capLeft = tileFrom` and the tail starts where `tileTo` ends): the first is the cut of the start part / start of the repeated stretch, the second the end of the stretch / start of the tail; both with the small triangle **above**. Coloured zones: orange = parts that do not repeat, green = repeated stretch.
- Unticking it shows **four lines**: the two of the repeated stretch, `tileFrom` and `tileTo`, are **green with the triangle above**; the other two have the triangle **below**: gold `capLeft` and magenta start of the tail (`capRight` counted from the right edge). So no pair (start part + start of repeat, end of repeat + tail) uses the same colour.
- Each line has a **triangular handle outside the image**: at the top (▼) for the two green ones, at the bottom (▲) for the yellow and the magenta; so you can tell which one moves even when lines overlap. The chosen one has its triangle bordered in white and its name and value appear, small, at the centre under the chart.
- They are dragged in steps of **1 image px**; with a line chosen, the ← → arrows move it by 1 px (Shift = 10, Ctrl+Shift = 50). On release the numbers go into the fields and into the direction's `skin.json`, and the bar updates.
- **Zoom**: "Fit" (default: the whole image in the available width), "−" "+", "1:1", Ctrl+wheel (centred on the cursor). Above 200% pixels look sharp. The wheel without Ctrl scrolls.
- Values written in the numeric fields show immediately as lines.

## "Images" tab (file selection)
For each direction ("Direction" menu) and for head, body, arrow toward the head, arrow toward the tail, "+" button, search field and search X there are two menus: the **file** and "**drawn for**" (right/left/down/up). The file menu lists the images actually present: in the `assets/skin/<name>` folder (first level, never the `_wip` subfolders), or in the imported theme. "(empty)" removes the key from the json (in directions: inherits from the base); a declared but absent file appears as "name (missing)". The base head and body cannot stay empty. While the editor is open images are read from that folder, so newly added files are also seen without rebuilding; on closing the compiled ones return.

## "Head" tab (composition)
- **Composition preview**: the head (light-blue frame) with the body (orange) as they sit in the chosen direction (mirrored on the left, rotated in vertical). The body is **dragged** in steps of 1 image px (arrows = 1 px, Shift = 10, Ctrl+Shift = 50; zoom with "−", "+", "Fit" or Ctrl+wheel): the values go into the direction's `skin.json` (`offsetX/offsetY` on the right, `offsetXLeft/offsetYLeft` on the left, `along/across` down and up; empty `across` = centred).
- **Draggable buttons** (3.2): above the body you also see the arrows (green), the "+" (magenta), the search field (gold) and its X (red); they are dragged and their `x`/`y` go into the chosen direction's block (on the right: top level). Positions use the same formulas as the bar and as origin the centre of the first icon of a files launcher; the preview is by eye.
- **Selection and pan**: a click on body or button selects it (solid yellow frame): the arrows move it by 1 px (Shift = 10, **Ctrl+Shift = 50**). The background is dragged to scroll the view (also with the middle button). On opening the zoom is fitted to the whole of head + body + buttons.
- **Multiple selection** (24 Dec): **Ctrl+click** or **Shift+click** adds/removes an element from the selection; **Shift+drag on the background** draws a box and selects the elements entirely inside it (with Ctrl they are added to those already chosen); **Ctrl+A** = all, **Esc** = only the body. Dragging one of the selected (or with the arrows) moves them all together; a click without moving on one of the selected leaves only it. With several elements a dashed white box appears around the whole.
- **Snapping and guide lines**: while dragging, sides and centres (horizontal and vertical) of the moving group snap to those of the fixed elements (head, body, unselected buttons) within 6 on-screen pixels; the **pink lines** show what coincides. Holding **Alt** excludes it for that drag; the "Snap" checkbox turns it off entirely. If the body is among the selected its buttons move with it, so the targets are the head alone. Keyboard arrows do not snap.
- **Align / distribute** (bar above the preview; active with at least 2 selected elements, distribution with at least 3): align left, vertical centre (centres on the same vertical line), right, top, horizontal centre, bottom, relative to the box containing the selection; **distribute** horizontally/vertically: ordered by position, the first and last stay put and the gaps between sides become equal. Moves are in whole pixels (a centre at half a pixel is rounded). The body has the buttons "on top": if body and buttons are selected together, the buttons move relative to the body (their `x`/`y` change), while a simple translation of the group does not touch `x`/`y`. On the left, aligning the arrows makes them "own" (writes their positions, like dragging them).
- **Scale**: slider + number (key `scale`, units per image pixel). Below, the real measure: head sizes and bar thickness in units (on-screen pixels with Windows zoom at 100%), the head at natural size and a ruler from 0 to 300.
- **Advanced**: the same position values in numeric fields.

## "⟳" button (re-read)
At the bottom, beside "Undo changes": re-reads from disk the `skin.json` and the list of images (for imported themes, re-reads the original folder or zip). It is useful if you edited the json by hand or added/removed images: every declared file (base and direction blocks) that no longer exists is **emptied** (together with its `drawn`); if the base head or body is missing it stays as it is and a warning appears. Unsaved changes in the editor are lost.

## Completeness check (editor)
At the top, beside "Copy ▾", there is a button: **green** "✓ Skin complete", or **orange** "⚠ Problems (n)". Clicking "Problems" opens the list: choosing an entry moves the editor to the section (and direction) to fix; entries without a section (like an invalid name) say what to correct (Name field). For every skin the **seven images** are mandatory, in the base part (directions inherit them): head, body, arrow toward the head, arrow toward the tail, + button, search field and search X. The check also reports: name (`name`) empty, longer than 64 characters or already used by another skin, declared but absent file (also in the `left`/`down`/`up` blocks), inconsistent body cuts (start part + tail beyond the width, "Repeat up to" ≤ "Repeat from"). In the Images tab the mandatory rows have no "(empty)" and the missing ones have a red border; the tab carries the ⚠ sign. The check updates at every change and after "⟳".

## Head-only scale (`head.scale`)
```json
"head": { "file": "head.png", "scale": 0.7 }
```
Multiplier on the general scale (`scale`) applied **only to the head**: 1 = same (default), 0.5 = half, allowed 0.05–5. Body, arrows, "+", search and distances do not change. Useful when the head image is bigger (or smaller) than usual. Body distances are in skin units: the head resizes from its top-left corner and the body stays where it is. In the editor: **Head** tab, "Head scale" slider.

## Body scale (`body.scale`)
```json
"body": { "file": "body.png", "scale": 0.8 }
```
Multiplier on the general scale applied to the **body and to what is measured on it**: sizes, cuts (`capLeft/capRight`, repeated stretch), `content.*`, distances from the head (`offsetX/Y`, `along`, `across`), `paddingLeft` and the X/Y **positions** of arrows, "+", search and X. Icons adapt by themselves. Button sizes, texts and values in units (`files.padding`, folder gaps and fonts) stay 1:1. 1 = same (default), allowed 0.05–5. Body distances are in body pixels. In the editor: **Head** tab, "Head scale" and "Body scale" sliders.

## Pet (hidden launcher, 23 Dec)
The "Pet" type launcher (unlocked with Ctrl+Shift+E, see [PET.md](PET.md)) shows a **1:1** image: no cuts (`capLeft/capRight`), no repeated stretch, no content. Optional block in `skin.json`:
```json
"pet": { "file": "pet.png", "drawn": "right" }
```
- `drawn`: for which direction it is drawn (like `body.drawn`); if different from the opening direction it is mirrored or rotated.
- As with the body, each direction can have its own file in the direction block: `"left": { "pet": { "file": "left_pet.png" } }`, likewise `down` and `up` (in that block `drawn` is the direction itself). So up to four images.
- Size: image pixels × `scale`. Distances from the head are the body's (`body.offsetX/Y`, `offsetXLeft/YLeft`, `along`, `across`).
- **Without a `pet` block or with a missing file** the whole `body` is used as it is (natural image length, no cut or repetition). The Pet is optional: it does not count among the seven mandatory images.
- The editor does not yet have a Pet tab: for now the block is written by hand in `skin.json` (not verified that the editor keeps it on save: check).

## Categories (`categories`)
Optional key at the root of skin.json: list of tags to filter skins in Settings ("Category" combo: All + the existing ones). Example: `"categories": ["Animals", "Cats"]`. Maximum 8 per skin, 24 characters each, duplicates (same case-insensitive) are removed. Without the field the skin appears only in "All". In the editor they are managed as tags ("Categories" row).

**"People" is not distributed:** the folders `ale`, `ema`, `mamu`, `matty` are in `.gitignore` and `publish.cmd` excludes them from the exe (`-p:ExcludePeople=true`; `publish-ale.cmd` (local, not in git) includes them for the personal version); they exist only on the development PC. If they are missing the app works normally.

**"People" is hidden:** skins with the `People` category do not appear in any list (Settings, editor) until **Ctrl+Shift+P** is pressed in Settings (permanent unlock, `general.peopleUnlocked`). Before the unlock a launcher that uses them shows the default skin (the saved name stays). The category does not appear in the README gallery either (`tools/gen_skins_table.py`, constant `HIDDEN`).

## Complete (`complete`)
Optional root key: `"complete": true` is a note for skin authors (the skin is complete/publishable). Default `false`, present in every skin. Editor and Skin browser only: it changes nothing in the app.

## Realistic (`realistic`)
Optional key at the root of skin.json: `"realistic": true` marks skins of real people, characters or objects from movies and series (as opposed to drawings). Default `false`; present in every skin of the repository (true for the **TV** category for now). It is only a label: it does not change how the skin looks. It is shown in the editor (checkbox under the categories) and used by the filters of the **Skin browser** (editor only: button or Ctrl+Shift+B), the table where folder, name, categories and `realistic` of all skins can be edited and applied to the files (see the CHANGELOG).

## Folders: horizontal only
Since 23 Dec folders launchers open only horizontally (`right`/`left` directions): the `down`/`up` blocks apply to vertical files launchers. The old editor control "space for names in vertical" and the `folders.itemHeight` key (removed from the code) are no longer needed.

## Development from the repository: which skin.json is read
Working from the repository (exe in `src/Meowly/bin/...`, with `Meowly.sln` upstream), the app reads `skin.json` directly from `assets/skin/<name>/`, not from the embedded copy: changes saved by the editor are seen on restart even if the build did not regenerate the resources. Images stay the embedded ones (rebuild to see them change). A published exe or one copied elsewhere always uses the embedded skins.
