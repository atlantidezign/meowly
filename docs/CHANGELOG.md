# Changelog

**Version 1.0.0** (first public release; numbering restarts here). The v2.x, v3.x and 3.2 labels further down are internal development numbers: everything listed folds into 1.0.0. Features not yet tried on Windows are marked "to be tested". Dates are day/month (2026).

## Public build: only Base, Animals and Special skins (28 Dec)
- **Request**: the public version ships only the skins of the categories Base, Animals and Special; the others stay in git unchanged.
- **Now**: `publish.cmd` (normal build) runs `tools/make_public_props.ps1`, which reads every `assets/skin/*/skin.json` and writes `tools/public.local.props` (untracked) with the folders to leave out: all skins with none of the categories listed in the new tracked file `tools/public_categories.txt` (the `default` skin is always kept). The csproj imports it when `-p:PublicBuild=true` and removes those folders from the resources; the build stops with an error if the props file is missing. `publish-editor.cmd` and `publish-ale.cmd` are not public builds and keep every skin; `build.cmd` / `run.cmd` / IDE builds also keep everything. A launcher that used a skin missing from the build falls back to the default one, as for any unknown skin. Nothing is deleted or moved in the repository.
- **README**: `tools/gen_skins_table.py` now shows "Available skins" (any category in `public_categories.txt`) and a separate "In progress / Pending approval" section for the rest (Comics, Games, TV, ...), with a note that they are not in the public release yet. Same list drives both the script and the build.
- Not verifiable here (no Windows SDK): `publish.cmd`, the PowerShell script and the csproj `Remove` need a try on Windows (check the exe has 70 skins in Settings → Skin).

## Skin editor: dots, search padding and files previews (27 Dec)
- **Previews 1:1 with the bar**: the text and size calculations are no longer copied. New `Views/BarStyle.cs` (always compiled) holds, and `BarWindow` itself now uses: the folder column metrics (rows, row height, gaps, icon, text/space scales), the folder name `TextBlock` (font, size, bold, colour, trimming, margins), the search field template and style (size, font, colour, selection, placeholder position), the hover/selected opacities and the file icon size. The editor previews (Text, Search, Lines, Files) call the same functions. Previews also use greyscale text rendering, as in the bar (its window is layered/transparent, no ClearType). **Limits that cannot be identical**: the preview body is drawn from the cap/tile images with the same mirrored repetition but not through the bar's pixel-snapped bitmap composer; the editor window's DPI is used (the bar uses its own monitor's); the user's per-launcher icon reduction and item spacing are not applied (defaults); real icons are replaced by flat rectangles. Compile check: 0 errors; to be tested on Windows (behaviour of the bar itself is refactored, so give it a quick look too).
- **Direction buttons, hover**: the active button no longer reacts to the mouse (fixed accent background); the hover effect stays on the inactive ones (own button template with a `Tag="active"` trigger).
- **Text tab**: (1) `TextPreview`: a column of folder rows on a piece of the real body, with the real font, size, bold, colours, icon/name gap and max name width; first row idle, second "under the mouse", third "selected" (accent background at the bar's opacities), one name is long on purpose to show truncation. (2) `SearchTextPreview`: the search field image, with the cancel X at its real position and size (as in the Search tab preview), with an editable sample text (real font, size, colour and left/right margins) and the placeholder when empty; the sample is not saved. Both refresh as values change. Compile check: 0 errors; look to be tested on Windows.
- **Direction buttons**: the four buttons now use the same drawn arrow as the left-column square (one shared `ArrowPath`), slightly smaller, uniformly stretched so it is truly centred, and coloured with the accent colour (the active button has the accent background and the arrow in the accent-text colour). Compile check: 0 errors; look to be tested on Windows.
- **Lines tab**: each of the two blocks now has a small preview of the line on a piece of the real body (`LinePreview`): horizontal = two rows of a folders column with the line between them (thickness and margin follow `folders.spaceScale`, as in the bar); vertical = two file icons with the separator between them. Colour, opacity, thickness and margin update live; a disabled line says so. Mode tab unchanged. Compile check: 0 errors; to be tested on Windows.
- **Direction arrow** in the left column is now a drawn arrow (not a text glyph), so it sits exactly in the centre of its square.
- **Buttons**: after the pagination groups, a non-interactive test row with `maxDots` dots, left to right, the central one "on"; it uses the on/off PNGs or the drawn fallback with the real size, scale and spacing, and refreshes as values change (`DotsPreview`).
- **Search**: after the last group, a field preview like the margins editor with two lines for `search.paddingLeft/Right` (✥). No top/bottom lines on purpose: the text box has the full field height and the text is vertically centred, so vertical margins would do nothing.
  The preview also shows the search X at its real position and size relative to the field (its PNG; nothing if the skin has none), always up to date; view only. Also fixed: dragging the vertical margin lines ignored the 16 px border of the preview canvas.
- **Files**: preview of the real body (start cap, repeated section, tail) with 5 flat coloured rectangles as icons and a dashed element area, using the real insets, head-side padding, icon height, padding and spacing (`FilesPreview`). It shows the logical left-to-right box also for vertical and left directions. Inside the preview, a bold "Preview:" bar with − / + changes the number of rectangles (1 to 20, default 5); preview state only, never saved to skin.json, and it returns to 5 when the skin or the direction changes. Folders unchanged.
- Compile check with every symbol combination: 0 errors; look to be tested on Windows (body tiling is an approximation of `BarWindow`).

## Skin editor: graphical margins editor; ✥ on body position (27 Dec)
- **Request**: the Margins tab needs a small editor like the body cuts, with 2 horizontal and 2 vertical lines and triangles on opposite sides; the ✥ mark also on the head tab's advanced values.
- **Now**: new `Views/MarginPreview.cs` (editor builds only) shows the body image with the four `body.content` margins as draggable lines (left yellow / right magenta with triangles top / bottom; top green / bottom blue with triangles left / right), the free area dashed, 1 px steps, arrow keys (Shift = 10), Ctrl+wheel zoom, kept in sync with the number fields. The group carries the ✥ mark. In the Head tab, the "Advanced: numeric values" (body ↔ head X/Y) also carry ✥: the body can be dragged in the composition preview. The head scales stay numeric only. Compile check with every symbol combination: 0 errors; to be tested on Windows.

## Skin editor: ✥ mark for preview-editable groups; dots always on (27 Dec)
- **Request**: show which groups can be dragged in the preview; the "show dots" switch makes no sense.
- **Now**: in Buttons and Search, group titles whose elements are draggable in the preview (arrows, "+", first dot, search field, search X) start with a ✥ mark with the tooltip "Editable in the preview". Pagination is split: "first dot position" (✥) and "dot look" (spacing, scale, diameter, max). `pages.enabled` removed: dots always show with paged scrolling; the key in existing json files is ignored (no bundled skin had it set to false). Compile check: 0 errors; look to be tested on Windows.

## Skin editor: direction chosen with 4 buttons (27 Dec)
- **Request**: the "Direction" dropdown was awkward to use.
- **Now**: four arrow buttons (→ ← ↓ ↑) replace it; the full text of each direction is in its tooltip. Exactly one is always active (highlighted); clicking the active one does nothing. All the logic is unchanged (inheritance from base, Copy ▾, section memory). Code: `VersePicker` in `SkinEditorWindow.cs`. Compile check with every symbol combination: 0 errors; look and behaviour on Windows to be tested.

## Skin editor: current direction shown as an arrow square (27 Dec)
- **Request**: in the left column, the bordered box above "Look" held the direction name and stretched to full width.
- **Now**: it shows only the direction arrow in a small square that fits its content (full name in the tooltip). Compile check with every symbol combination: 0 errors; look to be tested on Windows.

## Editing tools only in dedicated builds (27 Dec)
- **Request**: two kinds of users: those who only use the app, and those who also create skins.
- **Now**: compile symbol `EDITOR_BUILD` (csproj `EditorBuild`, on by default for build.cmd / run.cmd / IDE): skin editor, skin browser, composition/cut previews, skin admin service, the Ctrl+Shift+E / B shortcuts and the Pet launcher type. `publish.cmd` = normal build (none of it); `publish-editor.cmd` = for skin authors. Without the symbol the code is not even compiled. Compile check with every combination: 0 errors; XAML/resources and the .cmd scripts not verifiable here, to be tried on Windows.
- Public guides no longer mention the hidden tools; the removed text and the build notes are in docs/STRUMENTI_EDITOR.md.

## README: skins are not final (27 Dec)
- **Request**: a notice in the skins section. Added right under the generated gallery (outside the `SKINS:START/END` block, so `tools/gen_skins_table.py` does not overwrite it): all skins are not final and may still change during development. Not app code.

## Skin browser: selection by realistic/complete, Apply on the right (27 Dec)
- **Selection bar**: besides "all" and "by category", two new criteria like the filters: pick Realistic yes/no or Complete yes/no and Select/Deselect the listed rows with that value. **Apply modified** and **Revert all** are now right-aligned in the "Edit selected" row. Compile check: 0 errors; to be tried on Windows.

## Skin browser: no Origin column, icon buttons, thumbnails -10% (27 Dec)
- **Request**: drop the "Origin" column and its filter; per-row Apply/Revert as two small icons; thumbnails about 10% smaller than the previous step.
- **Now**: no Origin column, filter or sort (the internal kind is only used for the repository warnings); row buttons are two icons (check = Apply, arrow = Revert, tooltips); thumbnail height 76 -> 68 (decoded at 144 px), columns narrowed accordingly. Compile check: 0 errors; to be tried on Windows.

## Skin browser: bigger thumbnails, three toolbars, "copy base verse" procedure (27 Dec)
- **Request**: thumbnails 1.5-1.8x bigger (same proportions); bars reorganized so that filters, selection and edits are clearly separate; a button to run procedures on the selected skins.
- **Thumbnails**: head/body height 44 -> 76 (decoded at 160 px), columns widened, default window 1600x900 (horizontal scroll if narrower).
- **Three labelled bars**: **Filters** (search in folder/name/categories, category, realistic, complete, origin, modified only) - **Selection** (select all listed / deselect all, pick a category and select/deselect the listed rows that have it; changes no data) - **Edit selected** (realistic yes/no, complete yes/no, add/remove category: they change the cells, then Apply as usual; then the procedure and Apply modified / Revert all at the end).
- **Procedure "Copy base verse to the other 3"**: for the selected skins (never the default skin, nor read-only rows), after confirmation copies the base verse (root of skin.json) into `left`, `down` and `up`, with the same logic as the editor's "Copy this verse to... > All other verses" (offset keys converted). **It writes to disk immediately**, it does not go through Apply. `SkinService.CopyBaseToVerses`; `NotVerse` and `ConvertOffsets` of the editor are now `internal`, and `NotVerse` also excludes `realistic`, `complete`, `test` (they are never copied into verse blocks). Compile check: 0 errors; to be tried on Windows (look of the bars, row height, the copy on real files).

## Fields `complete` and `realistic` (27 Dec)
- **Request**: `realistic` is also true for four more skins; and a second boolean on every skin, to note that a skin is complete/publishable.
- **Field `complete`**: optional root key of `skin.json` (`"complete": false` by default), added to all 123 skins right after `realistic`. `SkinDef.Complete`, `SkinMeta.Complete`, `SkinService.SetComplete`. **Editor/Skin browser only** (not in the normal app UI): checkbox in the editor under `realistic`, and in the browser a "Complete" column (editable checkbox, sortable, with its own filter "Complete: all / only / not", included in the change summary and in Apply/Revert). Compile check: 0 errors; to be tried on Windows.

## Skin browser and `realistic` field (27 Dec)
- **Request**: a panel that lists every skin (folder name, skin name, head and body image, categories) with sortable columns and filters, where those fields can be edited and written back to the `skin.json` and to the real folder name; plus a new field `realistic` (default false, true for the TV skins).
- **Field `realistic`**: new optional root key of `skin.json` (`"realistic": true`), added to **all** skins (true only for the 18 skins of the **TV** category, for now: the others will be decided one by one). `SkinDef.Realistic`, `SkinService.IsRealistic`. It is just a label for filtering. Shown in the skin editor (checkbox under the categories, saved with "Save to skin.json"); it is an editor-only concept and is not shown in Settings.
- **Skin browser** (`Views/SkinBrowserWindow.cs`, new window, sibling of the editor): opens **only from the skin editor** (button or **Ctrl+Shift+B**), i.e. behind the editor's unlock (Ctrl+Shift+E); it is not part of the normal app UI. One row per skin: head and body thumbnails (same height, decoded small and lazily, so the whole skins are not loaded), folder, name, categories (tags), realistic (checkbox), origin (built-in / test / imported). Click a header to sort (again to reverse): modified, folder, name, categories, realistic, origin. Filters: text search (folder, name, categories), category, realistic yes/no, origin, "modified only".
- **Editing**: right in the cells. A modified row gets a tinted background and a dot; each row has **Apply** and **Revert**, the top bar has **Apply modified (n)** and **Revert all**. Rows can be selected (click, Ctrl/Shift+click, Ctrl+A, Esc) to set/clear realistic or add/remove a category on many skins at once. Closing the window with unapplied changes asks Apply all / Discard / Cancel.
- **Checks before applying** (errors shown under the row, the row cannot be applied while it has one): folder not empty, max 40 characters, only `a-z 0-9 - _`, not starting with `-`/`_`, not a Windows reserved name, not used by another skin (or by another pending row, or already on disk), the default skin cannot be renamed; name not empty, max 64 characters, unique (also against the other pending rows). A summary dialog lists what changes before anything is written.
- **Writing**: built-in skin (works only when the app runs from the repository, next to `Meowly.sln`; otherwise the row is read-only with the reason): the `skin.json` is rewritten in place (key order, line endings and BOM kept) and, if the folder changed, `assets/skin/<old>` is renamed to `<new>`. Imported skin (in `%AppData%\Meowly\themes`): the same on the themes folder. A skin whose editor is open is read-only in the browser until the editor is closed. Launchers using a renamed skin are moved to the new name (`AppController.SkinRenamed`) and the Settings lists are refreshed.
- **Renaming a built-in folder**: the exe still contains the old name until it is rebuilt, so `SkinService` keeps an alias (id in use <-> id compiled, `ToCurrent`/`ToBinary`, `BinaryId`) to keep reading the compiled resources. After renaming you need **`git mv`/commit** and a **rebuild before restarting**: if the app is restarted without rebuilding, the saved config points to a folder the exe does not know and those launchers fall back to the default skin (this is how the config already treated unknown skins).
- **Side change**: `SkinService.CategoriesOf` (and so `IsHidden`/`AllCategories`) now reads the categories from the json (`MetaOf`) instead of loading the whole skin with its images: much cheaper lists.
- **Code**: `Services/SkinService.Admin.cs` (new, `SkinService` became `partial`: `MetaOf`, `ApplyMeta`, `CheckFolder`, `WhyReadOnly`, `ThumbBytes`...), `Views/SkinBrowserWindow.cs` (new), `SkinEditorWindow` (`IsOpenOn`, realistic checkbox, button, Ctrl+Shift+B), `SettingsWindow` (button, shortcut), `AppController.SkinRenamed`, `Loc` (`sb.*` keys it/en). C# compile check: 0 errors. **Not verifiable without Windows**: layout/look of the window in both themes, thumbnails, the folder rename on real disk (locked folders, antivirus), the alias after a rename. To be tried on Windows.

## 37 more skins from `_wip/work/todo`, new "TV" category (27 Dec)
- Same procedure as the previous batches: one folder per `NAME_head.png`/`NAME_body.png` pair, with the other files and the `skin.json` taken from an existing skin (geometry still to be tuned with the editor). The category comes from the source subfolder.
- **Animals** (not test): Lab. **Comics** (test): Alby, Ary, Catty, Dylan, Garfy, Goku, Holly, Martin, Naruto, One Piece, Snoopy, Tex, Toty, Zagor, Zero. **Games** (test): GTA F, GTA M, Halo.
- **TV** (new category, test): A-Team (Bar, Han, Mur, Tem), Caprica, Fletcher, Ken, KITT, Mac, Magnum, Ralph, Roma (Dandy, Freddo, Liba), Star Trek (Kirk, Spock), X-Files (Molder, Scully). Folder ids use hyphens (`ateam-bar`, `xfiles-scully`).
- README gallery regenerated (`tools/gen_skins_table.py`): 119 skins. Not app code: nothing to compile.

## Public documentation in English (27 Dec)
- **Request**: some documents were English (README, in-app manual) and others Italian (CHANGELOG, SKINS, user guide): a legacy of the project. Public documents must be English.
- **Now**: `docs/CHANGELOG.md` (this file) and `docs/SKINS.md` are English translations; the English user guide moved from `docs/en/USER_GUIDE.md` to `docs/USER_GUIDE.md`. The Italian originals are kept in `docs/it/` (`CHANGELOG.md`, `SKINS.md`, `GUIDA_UTENTE.md`) and are no longer updated, except the user guide which is also the Italian in-app manual. STATO, TODO, ARCHITETTURA and PET stay Italian as internal notes. **From now on new CHANGELOG entries are written in English.**
- Links updated in `README.md`, `docs/README.md`, `docs/ARCHITETTURA.md`, `docs/STATO.md`, `docs/TODO.md`; `Meowly.csproj` embeds `docs/it/GUIDA_UTENTE.md` (`Manual.it.md`) and `docs/USER_GUIDE.md` (`Manual.en.md`). Not built on Windows: check that the manual still opens in both languages.

## Disclaimer in the README (27 Dec)
- **Request**: the main README (English) gets a short new "Disclaimer" section, before "Build": non-profit project; skins that resemble characters from comics, cartoons, video games etc. are a fan tribute; if you believe they violate a copyright, write to atlantidezign@gmail.com with a subject line saying it is a copyright report, and they will be removed. Documentation only, no code.

## Skin gallery in the README (26 Dec)
- **Request**: in the main README (English) a "Skins (N skins)" paragraph with a table split by category: reduced head (~25%) and name below.
- New `tools/gen_skins_table.py` (Python 3, standard library only): reads `name` and `categories` from every `assets/skin/*/skin.json` and the `head.png`, and rewrites the block between `<!-- SKINS:START -->` and `<!-- SKINS:END -->` in the README (title with the count, one HTML table per category, 6 columns, head at 130 px). Skins without `categories` go under "Other". Test skins are included too.
- **Re-run it** (`python tools/gen_skins_table.py`) every time a skin is added, renamed or recategorised; `--check` only verifies (exits with 1 if the README is stale). Do not edit the generated block by hand.
- First generation: 86 skins (Animals 63, Comics 7, Games 5, Special 1, Other 5). Not app code: nothing to compile.
- **Update (26 Dec)**: **Base** category (first in the README) for Capy, Corgy, Meow, Mukky and Tricy (`categories` in their skin.json); the "Glassy" skin renamed "Gummy" (name and folder `assets/skin/gummy`, no other reference in the code). Lara moved to **Games**. Gallery regenerated: 86 skins.

## 8 more animal skins from `_wip/work/todo` (26 Dec)
- Same procedure (based on an existing skin, geometry to be tuned with the editor), **Animals** category, not test skins: Alien, Cavia, Ciwa, Dodo, Gyra, Indy, Spider, Yeti.

## 6 more skins from `_wip/work/todo` (26 Dec)
- Created from `NAME_body.png`/`NAME_head.png` pairs like the previous batch (files and `skin.json` taken from an existing skin, geometry to be tuned with the editor). All are test skins.
- **Comics**: Goldrake, Great Mazinger, Jeeg, Mazinger Z, Video Girl Ai. **Games**: Sakai.
- The "Doraemon1" skin (previous batch) is now the only Doraemon: visible name "Doraemon" (the folder was already `doraemon`, no references to change).

## New skins from `_wip/work/todo` (26 Dec)
- 16 new skins created from `NAME_body.png`/`NAME_head.png` pairs: folder `assets/skin/NAME/` with `head.png` and `body.png` (renamed), plus the other files and the `skin.json` taken from an existing skin (name, category and test flag updated; the geometry and positions of the base skin still to be tuned with the editor for each skin).
- **Animals** (not test): Bassot, Coccy, Gray, Gufy, Orsy, Polar, Quack, Riccio, Scimmy, Scotty.
- **Comics** (test): Doraemon1, Doraemon2, Mazy. **Games** (test): Aloy, Kratos. **Special** (test): Glassy.

## Missing items in the launcher (24 Dec)
- **Request**: what happens if a program or folder no longer exists (uninstalled/deleted). Before: a red dot with "!" and a click that tried to launch anyway.
- **Now**: the icon is greyed out and faded (`Imaging.Gray`, alpha preserved) with a red "forbidden" sign at the bottom right; tooltip with "⚠ Path not found", the path and "Click: edit the path". A click (and Enter from the search) opens "Edit item" instead of launching; right-click (edit, delete), dragging and selection still work; "Launch" and "Show in Explorer" are disabled. The contents of folders (virtual entries) are never flagged.
- **Re-check**: every time the bar opens and when Settings closes (`LaunchService.InvalidateExistence`, `AppController.RecheckTargets`); after editing an item the bar redraws by itself.
- **Non-blocking**: network drives (UNC/mapped), USB and optical drives are checked in a `Task`; until the result arrives the last known state applies (initially "exists"), then `ExistenceChanged` redraws bars and list.
- Code: `LaunchService`, `Imaging.Gray`, `BarWindow` (`IconFor`, `MakeTile`, `TipFor`, `LaunchItem`, `FillItemMenu`, `OpenBar`), `AppController`, `Loc` (`bar.brokenHint`). IT/EN guides and ARCHITETTURA updated. Compiles (C# check), **to be tested on Windows** (grey, sign, click, unplugged USB drive, unreachable network share).

## Dot pagination and exact pages (24 Dec)
- **Request**: a page indicator (filled dot = current, empty = others) with paged scrolling, and pages "N by N" without repeating the last icon.
- **Exact pages** (`arrowItems = 0`): the arrows go from one page to the next (start of every N icons, N = fully visible ones, computed in `BarWindow.BuildPages` at every layout); the last page stops at the end of travel. Before, the last visible icon became the first of the next page.
- **Dots**: new `pages` block in skin.json (`enabled`, `on`/`off` with `file`/`drawn`, `x`, `y`, `spacing`, `scale`, `size`, `maxDots`; per direction like the buttons), see SKINS.md. Without images: circles drawn with the `item.accent` colour. A click on a dot jumps to that page; they update with the arrows, wheel and animations (`UpdateDots` from `ScrollChanged`); more pages than `maxDots` = sliding window. Only with `arrowItems = 0`.
- **Hover**: the dot under the mouse grows (×1.3, 120 ms; constant `DotHoverScale`, not in json or UI). Exact pages stay only with `arrowItems = 0`: with scrolling by N icons the dots do not appear (with 100 icons and N=3 there would be 34).
- **Internal rule**: with only the `on` image the empty dot is the same image at 60% opacity (`Skin.PageOffAlpha`).
- **All skins** (except `_tatty`): default `pagination_on.png` and `pagination_off.png` copied and only the basic `pages` block (default values) added to each: the `left`/`down`/`up` directions fall back to the base image and rotate it themselves.
- **Default skin**: `pages` blocks added (base and per direction) with `pagination_on/off.png` and the `left_`/`down_`/`up_` copies.
- **Skin editor**: image rows "Pagination: filled / empty dot", group in the "Buttons" tab, first dot draggable in the preview (key `pages`).
- Code: `SkinService` (`SkinPages`, `Skin.PageOn/Off*`), `BarWindow` (`BuildPages`, `GoPage`, `UpdateDots`, rectangle in `ComputeLayout`), `SkinEditorWindow`. C# compilation to be verified, **to be tested on Windows** (dot position, click, vertical and left-opening).

## Documentation: tamagotchi and guides cleanup (24 Dec)
- Removed from TODO, STATO, PET and ARCHITETTURA the "tamagotchi" ideas, collectible/downloadable/purchasable items and paid unlock (the history below stays as it is). IT/EN user guides (which are also the in-app manual) updated with paged arrows, splash, opening animation, skin editor (cuts, colours, Pet handle).

## Opening and closing the body (24 Dec)
- Slide effect (as before): the body opens with a clip that grows in width (260 ms, EaseOut) and closes the opposite way (200 ms, EaseIn), with no opacity animation. New: the visible area starts from the centre of the head, on axis, and moves toward the other side (open to the right: from the centre of the face to the right; for left, vertical and Pet it is the same in the matching direction). Beyond the head you no longer see the rectangle at the sides of the face. Code: `BarWindow.Animate`, margin of `_clip` and `_visW`/`_headC` in `ComputeLayout`. To be tested on Windows.

## Startup splash (24 Dec)
- At startup the logo appears immediately (`Assets/naming.png`, the same as in the "?" tab) with a transparent background and a size proportional to the work area (11% of the width, min 150, max 240 WPF units: ~210 px on 1920), at the centre of the work area of the primary screen; it stays at least ~0.9 s and then fades (0.35 s). It takes neither focus nor clicks, and does not appear in the taskbar. New `Views/SplashWindow.cs`, called from `App.OnStartup` before `AppController.Start`. If the splash fails, startup continues anyway.
- Not tried on Windows (compiles only in the C# check, XAML not involved).

## Scroll arrows by page (24 Dec)
- **Request**: the arrows scrolled one icon at a time, inconvenient with many icons. Now by default they scroll by one **page**: with 100 icons and 20 visible (1-20) the right arrow shows 20-39 (the last visible one becomes the first), the left does the reverse; always on multiples, never cut-off icons, and at the end of travel it stops on the last step.
- **Option**: `general.arrowItems` (0 = page, default; N = N icons per click), slider "Scroll with arrows: icons per click (0 = one page)", 0-20, in Settings → General → "Scrolling and tooltips". Holding the arrow repeats. The wheel is unchanged (`wheelLines`).
- Code: `BarWindow.Arrow`, `AppConfig.ArrowItems`, `Loc set.arrowItems`. To be tested on Windows (not compiled here).

## Skin editor: snapping, multiple selection, align and distribute (24 Dec)
- **Request**: in the composition preview (where body and buttons are moved) a help to align them, the ability to move several elements together, align/distribute buttons and larger keyboard steps.
- **Snapping with guide lines**: sides and centres of the dragged group snap to those of the fixed elements (head, body, unselected buttons) within 6 on-screen px (constant distance at any zoom); pink lines where they coincide. Alt = no snapping, "Snap" checkbox = off.
- **Multiple selection**: Ctrl/Shift+click, Shift+drag on the background (box: selects what is entirely inside; Ctrl = add), Ctrl+A, Esc. They are dragged and moved with the arrows all together.
- **Align** (left, vertical centre, right, top, horizontal centre, bottom) and **distribute** (horizontal, vertical: first and last stay put, equal gaps) with 8 icon buttons above the preview; active with at least 2 (distribute 3) selected elements.
- **Keyboard**: arrows 1 px, Shift 10, **Ctrl+Shift 50** in the composition preview and in the body cuts preview (CutPreview); in numeric fields Ctrl+Shift+arrow = ×100 (Shift = ×10).
- **Model**: buttons are positioned relative to the body, so moving the body moves them with it; with body and buttons both selected the body takes the whole shift and the buttons keep only the difference (`ApplyDeltas`). All moves are on-screen and go through the same conversions as before (`Move`, `ToLogical`), so they hold in all 4 directions. One json write per operation (`Commit`); a click without moving no longer rewrites the body.
- Code: `ComposePreview` rewritten in the selection/drag/keyboard parts (`AttachDrag`, `SnapDelta`, `ShowGuides`, `DoAlign`, `DoDistribute`, marquee); `CutPreview` and `SkinEditorWindow.Nudge` only for the Ctrl+Shift step. Compiles in the C# check (no errors in my files), **to be tested on Windows** (button icons, guide lines, selection box).
- **Note**: the C# check reports an error in `CutPreview.cs` line ~65 (`bar` already declared in an outer scope, CS0136): it comes from the cut-colour change made in parallel, not from this one.

## Skin editor: colours of the body cuts chart (24 Dec)
- **Request**: in the body cuts chart the same colour must not be used for two elements of a "pair" (start part/repeat, repeat/tail).
- **Now**: the repeat cuts (`tileFrom`, `tileTo`) are green with the small triangle **above**; `capLeft` (gold) and tail start (`capRight`, magenta) have the small triangle **below**. With linked cuts the two green lines with the triangle above remain. Colours and shape update when "Link the cuts" is toggled.
- Code: `CutPreview` (`Green`, `ColorOf`, `UpdateVisuals`). C# compilation to be verified, **to be tested on Windows**.

## Pet: handle to lengthen/shorten the body (24 Dec)
- **Decision**: no tamagotchi; the Pet is for trying body extensions (cuts and repeats) by hand.
- **Pet without its own image** (`pet*.png` absent): it now shows the real body (left tail + mirrored repeated stretch + right tail) at the chosen length, no longer the fixed whole image. With `pet*.png` the behaviour stays the 1:1 one without a handle.
- **Handle**: when the mouse passes over the Pet, beyond the end of the body (tail side) a handle appears; dragging it lengthens or shortens the body, in all directions (for left/up the window grows on the side opposite the head). Limits: minimum = only the two tails, maximum = up to the monitor edge.
- **Hover** (fixed): fully transparent pixels of a layered window let the mouse through (so the "empty" under the feet triggered the exit). Now the whole Pet window and the handle zone have a nearly invisible background (alpha 1), so there is no empty space left. The handle is **overlaid inside the body**, just inside the visible bottom (the transparent part at the end of the tail is measured, `TrailingGap`), above the feet: the window no longer widens.
- **Memory**: the length is saved in `launchers[].petLength` (DIP, 0 = natural length of the body image) and re-read at every opening.
- Code: `BarWindow` (`PetHandle`, `SetupPetHandle`, `ComputePetLayout`, `PetRawMax`), `LauncherModel.PetLength`. Compiles in the C# check (0 errors in the touched files), **to be tested on Windows**.

## Skin editor: unsaved changes warning (23 Dec, evening)
- **Request**: if you changed a skin in the editor, before switching skin, closing the editor or quitting the application a warning must appear asking whether to save.
- **Dialog** (`ConfirmDialog.Choose`, texts in `Loc`: `ed.dirty`, `ed.saveBtn`, `ed.dontSave`, Italian and English): **Save** (writes the skin.json like "Save to skin.json"; if saving fails or is cancelled you stay in the editor), **Don't save** (changes are discarded and all launchers go back to the skin on disk), **Cancel** (nothing happens: the combo returns to the skin being edited, the window stays open, quitting the app is cancelled).
- **Flag**: `SkinEditorWindow._baseline` is the json as of the last load or save; `IsDirty` compares the json being edited against it. So "Undo changes", "⟳" and saving reset it by themselves, and putting a value back by hand does not count as a change. After "⟳" files emptied because they are no longer present count as an unsaved change. A name still in the field is applied first (`CommitName`).
- **Exit points handled**: skin change in the combo; window close (✕, Alt+F4: `OnClosing`); "Exit" from the tray menu and from the icon menu (`AppController.Exit` → `SkinEditorWindow.ConfirmClose`); Windows shutdown/logoff (`App.SessionEnding`, cancels the shutdown if you pick Cancel). Ctrl+Shift+E with the editor already open only brings it to the front, nothing is lost. There is no internal restart of the app.
- Compiles in the C# check (0 errors), **to be tested on Windows**.

## Multiple selection of heads (23 Dec)
- **Request**: move several launchers together and open/close them with a single click. The desktop selection rectangle belongs to Explorer and only selects its own icons: a window of another app cannot be selected that way, so the selection is Meowly's own.
- **Ctrl+click on a head** adds/removes it from the selection (outline in Accent colour, `AnchorWindow.SetSelected`). Dragging a selected head moves all the selected ones, each kept inside the desktop and saved on release (`AnchorWindow.MoveNoSave`). A click on a selected one opens all (or closes all if the clicked one is open), without closing the other bars. A click on an unselected head clears the selection.
- Code: `AppController.Selected`, `ToggleSelect`, `ClearSelection`, `ToggleSelectedBars`; `AnchorWindow.OnDown/OnMove/OnUp`. Deleting a launcher removes it from the selection. The selection is not saved (it lasts only while the app is open).
- Compiles in the C# check (0 errors), **to be tested on Windows**.

## Heads moved at startup, part two: tolerance and edge limits (23 Dec, evening)
- After the first fix the last head was still being moved: it was at ~1472 px, 16 px inside the previous head (the images have transparent margins, the visible body did not touch) and the rule moved it by 152 px. `PlaceAvoiding` now counts an overlap only if the **centre** of the head (half width and height at the centre) falls inside another head; before, 6 px of border were enough.
- `Clamp` (icon limit to the work area) also measures the head and not the window: near the right edge it no longer kicks in 22 px early.
- To be tested on Windows; not compiled.

## Heads moved at startup: the anti-overlap measures the head (23 Dec, evening)
- **Cause** (from the log and config.json): Windows imposes a minimum width on the icon window (166 px at 125% zoom, the head is 144). `AnchorWindow.PlaceAvoiding` measured the window, so two heads side by side but not overlapping (distance between 144 and 166 px) counted as "overlapping" and at startup the second one was moved right by width+8, cascading onto the others (final distances ~325 px, the fourth even onto another window). config.json did not accumulate anything: it was the rule moving them at every startup.
- **Fix**: `PlaceAvoiding` now uses the head size (`_img` × DPI), not the window size. Heads that touch without covering each other stay where they are. The rule remains for heads that truly overlap. The 175 px value given earlier no longer applies: it is enough not to cover each other (at 125%: 144 px).
- To be tested on Windows; the C# check was not run (change of a few lines, types unchanged).

## Head and body did not coincide on screen; diagnostic log (23 Dec)
- **Defect fixed**: the icon window (`AnchorWindow`) could be wider than the head (measured: 166 px against 144 at 125% zoom) and the image, in `Stretch.Fill` with no alignment, ended up centred. The bar is positioned relative to the top-left corner of the window, so the body appeared shifted by about half the difference (11 px) relative to the head, while the editor preview (head at zero) was right. Now `_img` has `HorizontalAlignment = Left` and `VerticalAlignment = Top`. Tried by Alessandro: head and body coincide. I still do not know why the window is wider than the head (it no longer matters).
- **Diagnostic log**: if the file `%TEMP%\meowly_debug.txt` exists, every bar positioning (`BarWindow.Reposition` / `RepositionVertical`, function `DebugLog`) appends a line to `%TEMP%\meowly_bar.log`: direction, skin, scale, along/across, sizes, head rectangle, computed and actual window position, work area. Without the file it does nothing. To turn it off just delete `meowly_debug.txt`.
- **Overlapping heads**: at startup and on screen change `AppController.ArrangeLaunchers` → `AnchorWindow.PlaceAvoiding` moves right (window width + 8 px, here 174) every head that covers another. To avoid being moved, heads must be at least about 175 px apart (at 125% zoom with 115-unit heads). It is not an accumulation: the positions saved in config.json do not change by themselves.
- Not compiled in the C# check, tried on Windows only for the alignment.

## Skin categories (23 Dec)
- New optional field `categories` in skin.json: list of tags, e.g. `"categories": ["Animals", "Cats"]` (max 8, 24 characters each, no duplicates regardless of case). Added to all built-in skins (Meow: Animals, Cats; Capy: Animals; Corgy: Animals, Dogs; Tricy: Animals, Cats; Mukky: Animals; Mamu and Tatty: Test), to be changed as you like. It is not a per-direction field (root only). `SkinDef.Categories`, `SkinService.CategoriesOf/AllCategories/InCategory/SetCategories/NormCategories`.
- **Editor**: a "Categories" row under the name, tag-style (`Ui.TagEditor`): × to remove one, field with a menu of existing categories + Enter or "+" to add one. It applies immediately, and is written to disk with "Save to skin.json".
- **Settings → Launcher**: before the "Look" combo there is the **"Category"** combo (All + the existing categories) that filters the skins in the combo below; if you switch launcher and its skin is not in the chosen category it returns to "All".
- **Settings → Skin**: the same combo above the list; in the detail the skin's categories, editable for **imported** skins (saved in their skin.json); for built-in ones they are read-only (change them from the editor).
- Compiles in the C# check (0 errors), **not tried on Windows**.

## Folders: text and space scale; removed `folders.itemHeight` (23 Dec)
- New keys `folders.textScale` (font, maximum name width, icon-name gap) and `folders.spaceScale` (gap between columns and rows, thickness and margin of the separator lines in folders): multipliers, default 1 (existing skins identical), 0.05–5; at 1 they disappear from skin.json. Icons follow the row height, so everything stays proportional and without overlaps. `body.scale` does not change them (they stay separate).
- Editor, Folders tab: two sliders with a number, "Scale of spaces and lines" and "Text scale". In the direction blocks, at 1 the value stays written (otherwise a base value other than 1 could not be overridden). Code: `SkinFolders.TextScale/SpaceScale`, `BarWindow.BuildFolders`, `SkinEditorWindow.CartelleTab`.
- **`folders.itemHeight` removed entirely** (`SkinFolders.ItemHeight`, clamp in `Normalize`, editor limits): it was the row height (0 = automatic) of the old one-column folders layout in vertical, removed on 23 Dec because folders are horizontal only. Verified that no `skin.json` uses it; if it appeared in one, it is ignored.
- Compiles in the C# check (0 errors in the touched files), **not tried on Windows**.

## Editor: "Preview" title and border on the direction (23 Dec)
- The right column has the small title **"Preview"** above the head+body composition. At the top of the left column the chosen direction sits inside a light square border. Compiles (C#), not tried on Windows.

## Editor, Body tab: cuts in the centre column, handles (23 Dec)
- The cuts preview (`CutPreview`) moves from the right column to the **centre column**, at the top of the Body tab; on the right the composition preview (`ComposePreview`) always stays, in all tabs. The instance detaches from the old page at every rebuild (`CorpoTab`) and, after saving the cuts, takes focus back for the arrows (`FocusAgain`). The wheel, if the preview has nothing to scroll, passes to the page.
- The lines have a **triangular handle outside the image** (14 px margin above and below): ▼ at the top for the two green ones (`capLeft`, `tileTo`), ▲ at the bottom for yellow (`tileFrom`) and magenta (tail); the selected one has a white border. Below the chart, centred and small, the name and value of the chosen line; the log below stays.
- Compiles in the C# check (0 errors), **not tried on Windows**.

## Ctrl+Shift+E on the icon and real preview in the editor (23 Dec)
- **Ctrl+Shift+E with the mouse over a launcher's icon** opens Settings on that launcher and immediately the skin editor (and the first time unlocks the Pet). The global shortcut (`RegisterHotKey`, `AnchorWindow`) is registered only while the mouse is over the icon, so it needs no focus and never occupies the combination. Inside Settings the key works as before. `AppController.ShowEditor`, `SettingsWindow.OpenEditor`. **To be tested on Windows** (another app using the same combination; multiple monitors).
- Editor, Head tab: below the scales a single **full-size preview with head and body in their real mutual positions** (same formulas as the bar, for all four directions), scrollable sideways; below, the 300-real-pixel ruler with a short note.

## Body scale, `body.scale` (23 Dec)
- New key `body.scale` (multiplier, default 1, 0.05–5): `Skin.BodyK = scale × body.scale` is the per-pixel unit of everything measured on the body: height and width, cuts (tails and repeated stretch), content margins (`body.content.*`), distances from the head (`offsetX/Y`, `along`, `across`), extra content space on the head side (`paddingLeft`) and the X/Y **positions** of arrows, "+", search and X. Icons follow on their own (percentage of the body's useful height).
- **Stay 1:1**: the sizes of arrows, "+", search field and X, the search field's inner margins, texts, `files.padding`, folder gaps and characters (values in units).
- Body distances are now in **body pixels** (with everything at 1 nothing changes); resizing the head does not move the body.
- Editor, Head tab: three sliders with a number (Scale, Head scale, Body scale); at 1 the key disappears from the json. The composition preview works in body pixels: head and buttons are adapted (`ComposePreview.Pose.BodyScale`).
- Compiles in the C# check (0 errors), **not tried on Windows**.

## Head-only scale (23 Dec)
- New key `head.scale` in `skin.json` (multiplier, default 1, allowed 0.05–5): the head size is `pixels × scale × head.scale`. Body, arrows, "+", search and all distances stay as before (useful when the head image is bigger or smaller than usual).
- Body distances (`offsetX/Y`, `along`, `across`) stay in skin units, not in head pixels: changing `head.scale` resizes the head from its top-left corner and the body does not move; if needed, adjust by dragging the body.
- Editor, Head tab: "Head scale" slider below "Scale" (0.05–5). The composition preview mirrors it at every change (`ComposePreview.Pose.HeadScale`); the "real size" ruler also uses `Skin.HeadW/H`.
- Compiles in the C# check (0 errors), **not tried on Windows**.

## "Pet" launcher (23 Dec)
- Third launcher type, **hidden**: it shows up in the type choice of "New…" only after pressing **Ctrl+Shift+E** in Settings (like the editor; a notice confirms the unlock the first time; key `general.petUnlocked` in the config, included in the backup). Idea and decisions: [PET.md](PET.md).
- The Pet has no icons, buttons, search or scrolling and accepts no files: it opens and closes (same width animation) showing a **1:1** image. All directions like files launchers (right/left; vertical down/up).
- Config: `type: "pet"` (version 3 unchanged; `items` always empty; an old version would read it as `files`).
- Skin: optional `pet` block (`file`, `drawn`) in `skin.json` and in the `left`/`down`/`up` blocks (one `pet.png` per direction, like the body). **Without an image** (today, no skin has one) the **whole body as-is** is used, with the distances from the head already in the skin. `SkinService`: `SkinPet`, `Skin.PetImage`.
- Code: `BarWindow` has a Pet mode (`Pet`, `ComputePetLayout`, `ComposePet`: no strip, arrows, "+", search, drop). Settings: for the Pet no search/icons/items (a note in place of the column); orientation free.
- Compiles in the C# check (0 errors), **not tried on Windows**.

## Development: the skin edited in the editor still looked old after restart (23 Dec)
- Cause: `SkinService.ReadEmbedded` always read `skin.json` from the compiled resources (`Meowly.g.resources`), while the editor saves to `assets/skin/<name>/skin.json`, outside the project. With `run.cmd` (`dotnet run`) the incremental build does not always regenerate the resource when only a file linked from outside the folder changes, so the app restarted with the old json.
- Fix: if the executable runs inside the repository (climbing up from the exe folder you find `assets/skin/<id>/skin.json` with `Meowly.sln` beside it) the `skin.json` on disk takes precedence over the embedded one (`SkinService.FindDevSkinFile`; unreadable json: falls back to the embedded one). Normal installs have no `Meowly.sln` and only use the embedded skins. Images stay the embedded ones (they do not change with the editor).
- C# compilation not verified in this session, **not tried on Windows**.

## Folders horizontal only; launcher type fixed (23 Dec)
- Alessandro's decision: **folders** launchers open only horizontally; vertical stays for **files** launchers.
- Settings → Launcher: the Orientation combo is disabled (on "Horizontal") for folders, with a localised hint (it/en, key `set.orientFoldersNote`). Folders launchers already saved as vertical go back to horizontal on load (`ConfigService`); `LauncherHost.IsVertical` and `BarWindow._vert` ignore vertical for folders.
- Removed `BarWindow.BuildFoldersVertical` (one-column layout) and, from the skin editor, the "space for names in vertical" control and the "Vertical only: row height" field. **No skin.json key was removed**: `folders.itemHeight` stays in the model (ignored) and in the files; to be decided whether to remove it.
- Verified in the code: the launcher type is set only at creation and there is no way to change it (Settings, import, backup). Stated explicitly in the user guide (it/en) and ARCHITETTURA.
- Documents updated: GUIDA_UTENTE (it/en), SKINS, ARCHITETTURA, STATO, TODO. Checked only with C# compilation; **not tried on Windows**.

## Search X always visible (23 Dec)
- The X appeared only with text in the field; with an empty field (as in the screenshots) it was not visible, while in the editor it is always drawn. Now with search active the X is always visible (`BarWindow.UpdateSearchVisibility` and `TextChanged`); with an empty field a click only gives focus to the field. `Panel.ZIndex` also added to the X for safety. Position and sizes, on the other hand, were correct (same formulas as the field, inside the unclipped overlay). Compilation not verified here; not tried on Windows.

## Search in the Corgy, Capy, Tricy, Mukky skins (23 Dec)
- These four skins had no `search` block in `skin.json`: without a field image the skin has no search, so field and X did not appear. Added the `search` block (field, X, `fontSize`, `paddingLeft`, `paddingRight`) and the `search` blocks of `left`, `down`, `up`, with Meow's values as a starting point; the 8 placeholder images `[left_|down_|up_]search_field.png` / `search_clear.png` were copied into the skin folders (a skin loads images only from its own folder, there is no fallback to `default`). No other value touched. **x/y/padding and drawings are starting points: to be tuned in the editor for each skin.** In the code the X appears only with text in the field (`BarWindow.TextChanged`/`UpdateSearchVisibility`); no C# code changed. Not tried on Windows.

## Copy ▾ between directions: body offsets converted (23 Dec)
- Check of the mirror rule: the same number gives the same mirrored drawing for `body.offsetX/offsetY` ↔ `offsetXLeft/offsetYLeft`, `content`, `paddingLeft`, the "+" button, search field and X (intended exceptions: order of arrows if the left direction has no x/y for them, order of icons and columns).
- Defect fixed: copying from the left direction to another, `offsetXLeft/offsetYLeft` ended up in the destination direction under a name not valid there and `offsetX/offsetY` stayed 0. Now `SkinEditorWindow.ConvertOffsets` converts the name in the copy (from and to the left direction). Rule described in SKINS.md.
- Checked only with C# code compilation; **not tried on Windows**.

## Documentation aligned and test results (22 Dec, night)
- README, docs/*, `docs/en/USER_GUIDE.md`, STATO and TODO re-read and updated. The Italian and English guides have the same sections and the same content; a line was added to both under "Common problems" about the "unknown publisher" warning (exe not yet signed with a distribution certificate).
- ARCHITETTURA: SettingsWindow described with five tabs (Launcher, Skin, Application, Data and backup, "?"); new "Publishing and signing the exe" section; structure updated with `publish.cmd`, `tools/` and `docs/en/`. docs/README: new row for building, publishing and signing.
- **Tried by Alessandro on Windows (ok):** "?" tab and manual, Application tab, editor notifications and "Problems (n)", Launcher tab columns, bar blinking, Ctrl+Shift+E. **Still to be tested:** exe signing, Name field, Copy ▾ between directions, skin import. The "not tried on Windows" wordings in the entries below are those of the time they were written.
- No code changes.

## `sign` option in publish.cmd (22 Dec)
- `publish.cmd sign` (also `publish.cmd small sign`, any order) publishes and then signs `publish\Meowly.exe` with **signtool** (SHA256, `/d "Meowly"`), then runs `signtool verify /pa`. Unknown arguments or a failed publish stop the script with a message.
- The certificate is given by its **thumbprint**: environment variable `MEOWLY_SIGN_THUMBPRINT` or the first line of `tools\sign.local.txt` (added to `.gitignore`). Optional timestamp with `MEOWLY_SIGN_TIMESTAMP` (e.g. `http://timestamp.digicert.com`, uses `/tr` + `/td SHA256`).
- If `signtool` is not in the PATH it looks in `Program Files (x86)\Windows Kits\10\bin\...\x64`; if it is not there, a clear error (install the Windows SDK or use the Developer Command Prompt). Clear message also if the thumbprint is missing. The header of `publish.cmd` has comments for adapting it to a real certificate (.pfx file, Azure Trusted Signing, USB token).
- New `tools\make_dev_cert.ps1`: creates (or reuses) the self-signed certificate `CN=Meowly Dev` in CurrentUser\My (RSA 3072, SHA256, 3 years), prints the thumbprint; `-Save` writes it to `tools\sign.local.txt`; `-Trust` (PowerShell as administrator) imports it into Trusted Root and Trusted Publishers. Manual instructions (certmgr/certlm) are in the script header.
- README updated ("Signing the exe" section). **Not tried on Windows** (neither the script nor the signing).

## docs/specs folder removed (22 Dec)
- Deleted `docs/specs/` (initial specifications and working images, not used by the code). Links removed from README and docs/README.

## docs/samples folder removed (22 Dec)
- Deleted `docs/samples/` (it contained import files with personal data). References updated in README, docs/README, ARCHITETTURA, GUIDA_UTENTE and USER_GUIDE. If the files were already committed they remain in git history.

## General tab → "Application", theme under language (22 Dec)
- The **General** tab is now called **Application** / *Application* (it holds startup, tray, scrolling, dividers: settings of the whole app). In it **Theme** is again under **Language** (no longer side by side). Guides updated. Not tried on Windows.

## "?" tab and user manual in the app (22 Dec)
- **Settings → General**: the About section and its button removed. New last tab **"?"** with the content of the old About window (logo, version, credits, links) and, further down, the **"Read the user manual"** button. The "About Meowly" menu entry (right-click on the head and tray) now opens the "?" tab. The `AboutDialog` window was replaced by `AboutPanel`.
- **Manual window** (`ManualWindow`): on the left the **index** (level 1-3 headings, one click jumps to the section; width remembered), on the right the text. Drawn by `MarkdownRenderer` (new, no dependencies): headings, paragraphs, lists (also nested), bold, italic, `code`, code blocks, quotes, rule, simple tables, http(s) and internal (`#anchor`) links. Colours follow the theme. Changing language with the manual open re-reads it immediately.
- **Embedded in the exe** (`EmbeddedResource` in `Meowly.csproj`): `docs/GUIDA_UTENTE.md` → `Manual.it.md`, `docs/en/USER_GUIDE.md` → `Manual.en.md`. The app's language is shown; if the translation were missing, Italian is shown with a notice. For a new language: `docs/<language>/USER_GUIDE.md`, a line in the csproj, the code in `Loc.Languages`.
- **User guide in English** (`docs/en/USER_GUIDE.md`, English is the app's default language): full translation of the guide; the skin editor is not described in it. The translation standby concerns only the editor and what is tied to it. Main README in English.
- C# compilation verified (0 errors); XAML/resources and window **not tried on Windows**.

## Skin editor: Name field, unique names and max 64 characters (22 Dec)
- **Editor**: below Skin/Direction there is the **Name** field (only the `name` field of skin.json, never the folder/id). Maximum 64 characters (also when pasting: the text is truncated and a warning appears), not empty, **unique** among all built-in and imported skins, case-insensitive. It is applied with Enter or on leaving the field; if invalid it is NOT applied: red card in the notifications and the field returns to the last valid name. The Skin list at the top updates with the new name. "Save to skin.json" refuses an invalid name; "Problems (n)" reports an empty, long or duplicate name.
- **Import**: the displayed name is adapted instead of failing (cut to 64, " 2", " 3"… if already used, also by a built-in skin) with a clear message; same rule when a theme is restored from the backup or the `themes` folder (in memory, the file is not touched). No imported theme can steal another skin's name any more.
- **Unique folders/ids**: already guaranteed (import and backup add `-2`, `-3`… if the id exists); there is no "save as" creating new folders.
- **Built-in skins**: the editor modifies them as before: the new name goes into the `skin.json` on disk (`assets/skin/<id>`, or wherever "Save" asks); the exe receives it at the next build. Current names (Meow, Capy, Corgy, Mukky, Tricy): no duplicates.
- "Save to skin.json" on an imported theme also updates the json kept in memory (before, the old one stayed until restart, and reloading in the editor brought back the old name).
- C# compilation verified (0 errors); **not tried on Windows**.

## Skin editor shortcut: Ctrl+Shift+E (22 Dec)
- The (hidden) shortcut, from Settings, that opens the skin parameters editor changes from Ctrl+Shift+T to **Ctrl+Shift+E** (E for Editor). There were no other conflicting global keyboard shortcuts: the app only has Esc/Enter in the search field and arrows/Shift/Ctrl in the previews and numeric fields.
- Code, GUIDA/README/SKINS/ARCHITETTURA/STATO/TODO updated. Not tried on Windows (not compiled here).

## Skin tab: search field no longer cut off in the preview (22 Dec)
- **Problem**: in the preview the search field (560 px image) appeared without its rounded right border. It was not the skin image (intact), but the `WrapPanel` of icons beside the head, limited to `MaxWidth = 420`: it cut off whatever was wider.
- **Now**: the limit is `max(420, widest image + 8)`, so no icon is cut; the `Viewbox` keeps scaling everything as a block.
- Not tried on Windows (simple C# change, not compiled here).

## Bar body: vertical lines on a very small skin (23 Dec, third fix)
- **Cause found** (in the "tatty" skin, `scale` 0.225): each body piece was resized **on its own** and the resize filter blends edge pixels with the transparent, so at every joint (and at every repeat of the stretch, every ~140 px) a lighter/darker line remained. The tatty PNG is clean: the columns at the cuts (410/411 and 1028–1030) are continuous in colour and transparency, so no change to the artwork is needed.
- **Fix** (`BarWindow.ComposeBody`): the whole strip (left tail + mirrored stretch + right tail) is first assembled **at the original resolution by copying pixels**, then scaled **once** to the device pixel width. Piece edges are no longer filtered.
- Note on tatty: `tileTo` (1030) exceeds the start of the tail by 2 px (1493−465 = 1028); it does not cause the line, but it is better to bring it to 1028 in the editor.
- C# compilation verified (BarWindow), not tried on Windows.

## Bar body: a single bitmap, no joints (23 Dec, second fix)
- **The first fix (1 px overlap) was not enough**: the thin line remained. The body is no longer made of three side-by-side elements (left tail, repeated stretch with `ImageBrush`, right tail) but of **one single bitmap** composed in memory at whole device pixels (`BarWindow.ComposeBody`, `RenderTargetBitmap`): tails at the edges, mirrored repeated stretch in the middle (which passes 1 px under the tails), body width rounded up to the pixel. The bitmap is shown without resampling (`NearestNeighbor`), even when rotated by 90° or mirrored. It is recomposed when skin, width, direction or monitor DPI change.
- **Diagnostics**: starting the app with the environment variable `MEOWLY_SEAM_DEBUG=1` a **magenta** background appears behind the body: if the line is magenta it is a hole in the body; if it stays the body colour it is in the PNG (semi-transparent pixels at the edges) or between head and body (two separate windows).
- C# compilation not verified for this change, not tried on Windows.

## Bar body: no more vertical thin line at the joints (23 Dec)
- **Problem**: sometimes a thin vertical line appeared in the body (near the head), where left tail, repeated stretch and right tail meet: with a non-integer scale or different DPI the edges fell on half pixels and a thread of transparency remained.
- **Fix** (`BarWindow`): the repeated stretch passes **1 px under the tails** (drawn on top), so a hole never remains; stretch width rounded to the pixel; `SnapsToDevicePixels` and `EdgeMode=Aliased` on tails, stretch and body. Applies to all four directions (the rotation is applied to the already composed body). The editor preview uses the whole body image (no joints), so it is not involved.
- C# compilation verified; not tried on Windows.

## Skin: "(default)" and test skins (23 Dec)
- **"(default)"**: in the Skin tab list, in the combos (Launcher and editor) and in the detail title, the default skin (id `default`, the one for new launchers and the fallback) has "(default)" after its name (the `name` in skin.json, e.g. "Meow (default)"). Localised it/en.
- **`"test": true`** (optional skin.json key): marks a skin as a test one even if it lives in `assets/skin` (so built-in). It appears with "(test)" and with "test (non-base)" instead of "built-in". Otherwise like the built-in ones: it cannot be removed from the app (remove it by deleting the folder and rebuilding). No other key touched.
- C# compilation verified; not tried on Windows.

## Skin tab: previews scaled as a block (22 Dec)
- **Problem**: after switching to 1:1 scale images (head, body, arrows, add, search) the preview came out huge.
- **Now**: the whole preview area (head with the elements beside it, and body) sits in a `Viewbox` that reduces it with **a single factor** (never enlarges), maximum height 220 px: the relative proportions between the images stay the real ones. No horizontal scroll: if the panel is narrow the preview shrinks further.
- To be tested on Windows (not verified here: C# compilation only).

## Launcher tab: columns with limits, item buttons on two rows (22 Dec)
- **Problem**: widening the first two columns (launcher list, settings) squeezed the third, the items one with the buttons at the bottom, until it vanished.
- **Now**: the items column has a minimum of **420 px**; the launcher list has a cap of **390 px** and the settings **690 px** (reference measures: window ~1550 px = 390 + 690 + 420). The effective cap lowers if the window is narrow, so the third column always has its space (dividers included: dragging stops at the limit).
- **Correction at startup and on resize**: remembered widths (`panelWidths`) or a saved window outside the limits are brought back inside; the minimum width of the Settings window rises from 860 to 980 px (a saved narrower window is widened).
- **Proportions**: in the code there is proportional scaling of the hand-adjusted columns, but in Alessandro's test (22 Dec) shrinking the window only narrows the third column. For now it stays that way; to be reconsidered (see TODO).
- **Item buttons**: two fixed rows: above the add buttons (files: "Add file" and "Add separator"; folders: "Add folder…" and "Add folder contents…"), below "Edit…", "Delete…" and the arrows; if space runs out each row wraps.
- C# compilation verified (0 errors); layout not tried on Windows.

## Settings: two-column General, full skin preview (22 Dec)
- **General**: language and theme are now side by side (label above, combo below). The rest is in two columns: on the left language/theme, behaviour and About (acts as a wildcard to balance), on the right scrolling and dividers. Columns have a minimum width; if the window is narrow the scroll bar appears.
- **Skin**: the preview shows head and body at real size (before they were shrunk) and, beside the head above the bar, the left/right arrow icons, "add", the search field and the clear button, if the skin has them. If the preview is wider than the panel the horizontal scroll bar appears.
- C# compilation verified; XAML/appearance not tried on Windows.

## More robust skin import (22 Dec)
- **Before**: the folder or zip name (not the `name` field) became the id; if it coincided with a built-in skin (default, capy, corgy, tricy, mukky…) the import was refused with "coincides with a built-in skin". Zips with files in the root or in a single folder worked; a parent folder (with the skin in a subfolder) did not.
- **Now**: no refusal because of the name: the skin gets `name-2`, `name-3`… and a message says so (built-in skins are never overwritten). `ReadSource` also accepts a parent folder with a single skin subfolder (folders starting with `_` or `.` are ignored). Clear, translated errors (`skin.err.*`): no skin.json (zip/folder), invalid zip, invalid skin.json with detail, missing files named. The zip is always closed. Not tried on Windows.

## Skin editor: notifications and "Problems" (22 Dec)
- Notification cards at the top right with a green (done), yellow (warning) or red (error) border and ✕: green and yellow disappear after about 5 s, red stays. Identical messages renew instead of doubling; the "Invalid value" error disappears when the value becomes valid again.
- The completeness check is now a button next to "Copy ▾": "✓ Skin complete" or "⚠ Problems (n)"; the list leads to the section and direction to fix.
- The **Copy ▾** button (copy/take a whole direction) is also documented here. Not tried on Windows.

## Whole-bar blinking (22 Dec)
- When the head blinks (Locate, launcher change in Settings) and the bar is open, the whole bar blinks in sync: `BarWindow.Flash()` called by `AnchorWindow.Flash()`. Not tried on Windows.

## Head thumbnail in the skin combos (22 Dec)
- In the skin choice combos (Settings → launcher, skin editor) a small (22 px) thumbnail of the skin's head appears before the name. Helper `Ui.FillSkinCombo`. Not tried on Windows.

## Build and run scripts (22 Dec)
- New `build.cmd` (Release, `debug`, `clean`) and `run.cmd` (Debug, `release`, `exe` / `exe debug` to launch the already built exe), in the style of `publish.cmd`. README updated. Not tried on Windows.

## Phase 1 (M1) — Skeleton, models, persistence
- Solution `Meowly.sln` and `src/Meowly/Meowly.csproj` (.NET 8 WPF + WinForms, CommunityToolkit.Mvvm, assets as `Resource`).
- Models: `AppConfig`, `ThemeConfig` (Anchor/Bar/Item), `GroupModel`, `LauncherItemModel`.
- `ConfigService`: atomic load/save, export/import with validation and backup, reset.
- `StartupService` (HKCU Run key) and `TrayService` (NotifyIcon + menu).

## Phase 2 (M2) — Anchor, slide-out bar, launching
- `AnchorWindow`: image-only / shape mode, selectable size, click vs drag, saved position, always above the bar.
- `BarWindow`: slides out from under the button in width only (no fade), empty initial part, automatic or forced height.
- `LaunchService` and `ShortcutService`: .exe, .lnk (resolved), folders in Explorer.

## Phase 3 (M3) — Groups, icons, drag & drop
- `IconExtractorService`: icons up to 128 px from exe/lnk/folders with PNG cache.
- Horizontal accordion groups with uniform headers, ellipsis + tooltip, "+" button.
- Drag & drop from Explorer and internal; context menus; `ConfirmDialog` ("Are you sure?"), `EditItemDialog`, `EditGroupDialog`, `AboutDialog` (Atlas logo).

## Phase 4 (M4) — Settings and theme
- `SettingsWindow` with 4 tabs; live theme for anchor, bar (gradient, opacity, border, shadow, padding, forced height), icons (size, spacing), label font and colour.

## Phase 5 (M5) — Polish and release
- PerMonitorV2 DPI manifest, limit to the current monitor with horizontal scrolling, red badge on paths not found.
- `publish.cmd`, `README.md`, user guide and architecture documentation.

## Single format
- Decided: JSON format of the spec + `runAsAdmin` (also in the edit dialog), `shell:` paths accepted. No converter in the app: the user's list was migrated once into an import file (later removed from the repository).

## Fixes
- The bar is no longer brought above the anchor when an icon is clicked (non-activatable window). Note: `Esc` no longer closes the bar.
- Position and size of the Settings window remembered between openings.

- JSON import: Append / Replace choice + confirmation; always a backup.

## v2 — Multiple launchers, graphic skin, language
- **Multiple launchers**: each icon + bar has its own name, saved position, groups and skin. Configuration `version: 2` (`launchers[]`); the customisable theme was removed.
- **Skin**: head + bar body (start, mirrored repeated centre, tail) from `head.png`/`body.png`/`skin.json`; scale in device-independent units (follows the DPI); "tail" animation; fixed height. Starter skin: Unicorn Cat. Guide in `docs/SKINS.md`.
- **Language** Italian/English: automatic from Windows (otherwise English), live change from settings.
- **Multiple selection** in the bar (Ctrl/Shift) with dragging, moving and deleting several icons.
- Import: Append/Replace on launchers; real example (later removed from the repository, see 22 Dec).

## v2.1 — Icon positioning
- Positions in physical pixels and continuous clamp to the monitor work area (while dragging, on load, on screen/DPI change).
- Automatic arrangement: icons never overlap (before, after an append import, launchers ended up on top of each other at the same edges).

- Default skin: head/body offsets recalibrated on the user's reference (offsetX 240, offsetY 170); the body does not end up under the taskbar.
- Command-line import: `--import file.json [--append]`.

- Settings → Launcher: monitor and X/Y position of each launcher (also updated by dragging the icon), "Locate" and "Locate all" (blinking).

- Guaranteed z-order: the bar can no longer end up above the head (hook on z-order change) and heads stay above all bars. Skin: `offsetY` 140.

## To verify on Windows
Full v2 build, real look of the skin (head/body offsets and icon margins in `skin.json`), head/bar z-order, drag & drop and multiple selection, real icons.


## v2.2
- Programs and shortcuts: only a larger icon, name in the tooltip (120 ms delay). Folders: name written inside the icon. Icons closer together.
- Removed the "show labels" option; parameters are in the skin (`item.*`).

## v2.3
- Opens to the left when the icon is in the right half of the monitor (mirrored body, optional `offsetXLeft/offsetYLeft` in the skin).
- Dragging the icon with the bar open, on release side and position update; if the bar no longer fits it closes.
- Fixed the bar/icon offset on monitors with different DPI: the bar is positioned in physical pixels relative to the icon, which leads.
- Fixed the missing link that kept the bar under the head.

## v2.4
- General option "Launcher always on top": above any window, and among themselves in list order (the first is topmost).
- In Settings the launchers are a list (no longer a combo) with ▲/▼ to reorder them.

## v2.5
- Interface theme: Like system / Light / Dark (General → Theme), immediate change. Own styles for windows, buttons, boxes, lists, tree, tabs, scrollbars, menus and tooltips (`Themes/Controls.xaml`, `Services/ThemeService.cs`); dark title bar and tray menu included. Native dialogs (Open/Save, colour picker) stay system ones.

## v3.0
- **Launchers by type**: *Files* (icons only, as large as possible; per-launcher options: size % and spacing) and *Folders* (2-row columns with icon and truncated name). A launcher accepts only its own type. Added the *contents* of a folder (first level).
- **Groups removed** (configuration v3; v2 ones upgrade themselves).
- **Scroll without the system bar**: graphic arrows only when needed (dimmed at the end of travel); graphic "+" without a label.
- **Skin reorganised**: `files`, `folders`, `separators`, `scroll`, `add`; removed `iconSize/width/appIconSize/appWidth/gap/labelPosition`.
- Horizontal/vertical separators configurable in the skin.
- Meowly logo (naming.png) without rounded corners.
- Robustness: startup errors in a message + `crash.log`; a second launch warns the first instance.

## v3.0.1
- Fixed the startup error on the theme ("read-only object"): theme brushes are now replaced instead of modified.
- Each launcher has a name shown when the mouse passes over the icon; if empty "Meowly" appears (the name can be emptied from Rename).
- If startup fails, the app closes (before it could stay alive without windows, preventing later launches).

## v3.0.2
- Skins are read from `assets/skin/<name>/` (images and `skin.json`): edit there and rebuild, no copies in `src`.
- Default skin: icons further left (`content.left` 380), arrows more separated, new measures for arrows and "+".
- Default skin: icons even further left (`content.left` 300), arrows at the same height and lower, "+" higher.
- Stepped scrolling: icons are never cut, the bar shows a whole number of icons and arrows/wheel move by one icon (or column) at a time. `scroll.speed` replaced by `scroll.repeatMs`.
- Scrolling like the system one but in modules: wheel = Windows lines (usually 3) per notch, arrow = 1 module, holding repeats; short animation (120 ms), always on multiples of an icon width.
- Skins are discovered automatically: a new folder in `assets/skin/<name>/` with its `skin.json` appears in Settings after rebuilding.
- Default skin: icons even further left (`content.left` 250); "+" centred on the first icon; arrows side by side with half the space, centred on the same point.
- `files.paddingLeft` / `folders.paddingLeft`: extra space from the head per launcher type (folders: 90). Graphic buttons are positioned relative to the centre of the first icon (relative x), so they follow the layout.
- With Settings open every icon shows its number (the same as in the list, the selected one highlighted) and blinks when you pick it. "Settings" from the menu of an icon or of its bar opens that launcher's settings directly.

- Tricy/Corgy/Capy skins: body cut points (capLeft/capRight/tileFrom/tileTo) and content computed on the real images (before they had the default skin's values and repeated paws/tail).
- About window: credit changed to "A project by Atlantide Design" with a link to https://github.com/atlantidezign/meowly (it/en).
- Fix for the crash on language change ("element already logical child of another"): rebuilding Settings is now deferred and first detaches the old contents.
- Real fix of the crash on language change (from crash.log): the Launcher tab reused two elements (type text and options panel) between one rebuild and the next; now they are recreated every time.

## 1.0.0 — last changes before release
- Version raised to **1.0.0** (project, About window, README).
- **Scrolling and tooltips move to the general settings**: arrow repeat (`general.scrollRepeatMs`, 90), wheel steps per notch (`general.wheelLines`, 0 = like Windows) and tooltip delay (`general.tooltipDelayMs`, 120) are no longer skin parameters (`scroll.repeatMs`, `scroll.wheelLines`, `item.tooltipDelayMs`, now ignored) but user preferences in Settings → General → "Scrolling and tooltips", with sliders (never empty boxes); removed from the editor's Buttons tab. To be tested on Windows.
- **Settings**: the "JSON data" tab (too technical) is now called **"Data & backup"** (Italian "Dati e backup").
- **Editor, reordered section list**: LOOK (Images, Head, Body, **Margins**: the former Content tab, renamed), POSITIONS (Buttons, Search), CONTENT (Text, Lines), MODES (Files, Folders). To be tested on Windows.
- **Launcher settings, position**: X and Y on two rows with label aligned to "Monitor" and − / + buttons (and up/down arrows, Shift ×10) that move the launcher immediately; Apply/Center/Locate buttons more spaced. Compiles in the C# check, not tried on Windows.
- **Editor, "per direction" part and "for all" part**: at the top of the list the name of the chosen direction appears, in grey italics; the sections down to the line depend on the direction. Below the line is CONTENT (Text, Lines and the new **Mode** tab with the files glow and the folders item background, each with a title): same style for all directions. The "MODES" group (Files, Folders) is now called **LAYOUT**, to avoid confusion with the tab. Compiles in the C# check, not tried on Windows.
- **Settings, position with limits**: X and Y accept only digits and stay inside the monitor work area (from 0 to width/height minus the icon); Enter, leaving the box, + and − apply, and the corrected value is written back. Empty box = current position. Item edit windows have only texts, no numbers. Compiles in the C# check, not tried on Windows.
- **Clean skin.json**: the old ignored keys `item.tooltipDelayMs`, `scroll.repeatMs`, `scroll.wheelLines` removed from the 4 skins.
- **Editor, consistent labels**: "Left arrow: X", "Field: X", "X button: X" etc.; in Search the button that clears the text is called "X button". Compiles in the C# check, not tried on Windows.
- **Editor, explanations**: each section (Body, Margins, Buttons, Search, Text, Lines, Files, Folders) opens with an explanation of max 2 lines, and each group of fields has an explanation line before the controls (as already in Images). Compiles in the C# check, not tried on Windows.
- **Glow around the icons of files launchers**: skin block `files.glow` (`enabled`, `color`, `size`, `alpha`; off by default), drawn with a shadow without offset. **Editor**: the list on the left now has two separate groups, "Files mode" (Files tab: icon measures, separator width, glow) and "Folders mode" (Folders tab); the Content tab keeps only the body margins. To be tested on Windows.
- **"Skin" tab in Settings** (for all users, the editor is not needed): list of skins with preview, "Use for the launcher", import from folder or zip (also by drag&drop), **export to zip** (to exchange them), remove (imported only, launchers switch to `default`), open themes folder. The "Import" section was removed from the editor. Compiles in the C# check, not tried on Windows. Planned next step: `.meowskin` extension.
- **Persistent imported themes**: importing from folder or zip copies the theme to `%APPDATA%\Meowly\themes\<name>` and it stays after restart and in backups; confirmation to overwrite an already imported name, refusal of built-in skin names, "Remove this theme" button. "Save to skin.json" updates the copy. To be tested on Windows.
- **Item background in folders launchers**: new skin block `folders.background` (`enabled`, `color`, `alpha`; off by default), drawn behind every item (icon + name), under the thin lines; in the editor, Folders section. Inherited per direction like the other fields. To be tested on Windows.
- **Editor, Folders tab**: fields grouped by what they act on (layout, icon and name, item background) with light horizontal lines between groups; in the background first the enabling checkbox, then colour and opacity. To be tested on Windows.
- **Editor, value checks**: every numeric field has a minimum and maximum (the same ones applied by skin loading): valid when typing, pasting and with the +/− buttons, keyboard arrows and Shift (×10); an out-of-range value is brought back to the limit with a warning. Boxes never stay empty: if the value is missing the direction's base or the skin's default is shown, and an emptied box returns to that value. A direction writes a value only if you change it, so it keeps inheriting from the base. To be tested on Windows.
- **Editor, grouped tabs**: Content (body margins / file measures), Buttons (one arrow, the other, "+", behaviour) and Search (field, X, text margins) also have their fields grouped with light lines. "Text, lines and colours" became two tabs, **Text** (font, sizes, colours) and **Lines** (horizontal and vertical lines, with the switch first). To be tested on Windows.
- **Items table (Settings)**: own flat style, no gradients, with light/dark theme colours (header, rows with a thin line, highlight and mouse hover as in the other lists), in `Themes/Controls.xaml`. Compiles in the C# check, XAML not verified on Windows.
- **Settings, refinements**: "About Meowly" button of normal size; wider labels in the middle column (wrapping only at whole words); launcher items in a flat table (Name, Type, Path) with light borders. Guide: new section that distinguishes dividers, separators and thin lines. To be tested on Windows.
- **Panels**: documentation aligned with Settings (three columns) and editor (section list, panel, preview).
- **Names**: in folders launchers the name is always visible, in files launchers only icons. No user option (the "Show names" option was removed).
- **Vertical, readable names**: if the name does not fit on one line it always wraps onto two lines (also inside a word, then truncated with "…"; slightly smaller font and taller row), with no parameters or options. The editor's completeness check warns when the thickness leaves the names less than 60 units. To be tested on Windows.
- Documentation reorganised: index in `docs/README.md`, user guide and skin-creator guide updated, architecture updated.

## Development 3.1 (folded into 1.0.0, to be tested on Windows)
- **Folders with contents**: exclusion filters by extension (`.ini;.db`) and by name with `*` `?`, "show hidden and system" option, sorting (name / date / type). Set from Edit on the item.
- **Shortcuts (.lnk)**: launched from the shell (they respect minimised window, the shortcut's administrator...). The target is resolved by hand only with "as administrator", own arguments or working folder.
- **Separators** in files launchers: new item (`kind: separator`), added from the "+" menu or from Settings, movable by dragging and deletable from the menu. Skin: `files.separatorWidth`, the line uses the `separators` style.
- **Four opening directions** (3.1): left to right (base), right to left, top to bottom, bottom to top. The direction is decided by the head's position on the monitor (left/right half for horizontal launchers, top/bottom half for vertical ones; "Orientation" menu per launcher). Each direction can have its own images (`left_*.png`, `down_*.png`, `up_*.png`, head included) and its own parameter block (`left`, `down`, `up` in skin.json); missing images are derived from the base ones (mirrored or rotated). Vertical folders have a single column without rows. See SKINS.md.
- **Skin parameters editor** (hidden tool, Ctrl+Shift+E from Settings): "Direction" menu to edit the parameters of each direction; immediate effect, saves to skin.json.
- Direction images **declared in skin.json** (`file` + `drawn` for head/body/arrows/+ in each direction, `left`/`down`/`up` blocks present in all skins with the same base files): no more searching for `left_*`/`down_*`/`up_*`/`v_*` by name. Mirror or rotation according to `drawn`. Arrows used on the left with `drawn: right` are now mirrored.
- `head.drawn` optional (the head stays upright if absent); dedicated up/down arrows documented in the `down`/`up` blocks.
- Publishing: `publish.cmd` now produces a SINGLE `Meowly.exe` (self-contained, compressed, no .pdb and no separate native dlls); `publish.cmd small` the light version that requires the .NET 8 Desktop Runtime. Version 3.1.0.
- `default_icon.png` renamed `author.png` (author's logo: "About" and fallback icon for files without an icon).
- Skin editor: the "Lines and colours" tab becomes **Text, lines and colours**: font and text sizes (folders, search), bold, colours and lines in one place.
- Skin editor: thin line at the right of the section list (closes the first column).
- Panel dividers configurable in Settings → General ("Panel dividers"): visible yes/no (off they stay draggable but invisible), width 2–12, opacity, colour (empty = theme). Keys `general.dividerVisible/dividerThickness/dividerAlpha/dividerColor`.
- Column widths (Settings and skin editor) and editor window size **remembered** in the configuration (`general.panelWidths`, per app, not per skin: the interface look follows the light/dark theme, not the bar skin). Dividers are now visible (thin, theme colour).
- **Reorganisation**: the skin editor now has three columns: list of grouped sections (Look: Images, Head, Body · Content: Content, Folders, Search, Buttons · Text, lines and colours · Tools: Import), section panel and preview always beside it (composition; the cuts in the Body section); dividers between columns can be dragged. Settings, Launcher tab, have three resizable columns: launcher list (with ▲ ▼, New, Rename, Delete) · launcher settings · items. Stacked buttons now have a gap between them.
- Skin editor, Head tab: the **selected** element (body or button) has a solid yellow frame and the keyboard **arrows** move it by 1 px (Shift = 10); **pan** by dragging the background (or with the middle button); default zoom fitted to head+body+buttons (not the whole plane), zoom with "−" "+" "1:1" and Ctrl+wheel around the view centre.
- Skin editor: **completeness check** (green/orange banner with the list of what is missing): head, body, two arrows, +, search field and X are mandatory; it also reports missing name, files declared but absent, inconsistent body cuts. Red rows and ⚠ on the Images tab.
- "Search…" field of the bar: the text is vertically centred and disappears when the field has the cursor.
- Skin editor: "Save" also applies the skin to all launchers before writing the file.
- Skin editor: the window can be resized (800×880 on opening, minimum 640×560); tabs take the remaining space, above the previews and buttons.
- Skin editor: the import buttons (folder / zip) are in the new **Import** tab, which also has an area where you can drag the theme's folder or zip from Explorer.
- Skin editor: colours are chosen with the picker (clickable swatch + hexadecimal), the font with a menu of basic Windows fonts (a different name typed by hand in skin.json stays in the list); changing direction or skin you stay on the tab you were in.
- Launcher settings: the Apply / Center / Locate / Locate all buttons go on a second row (before "Locate all" was cut off); new **Center**: brings the icon to the centre of the chosen monitor's work area.
- Single application icon: `Assets/icon.png` (formerly `shape.png`) is the source; `tools/make_ico.py` derives `meowly.ico` from it (exe, tray) and all windows use the same icon (before Settings used the skin's head). Removed `mascotte.png`, unused.
- Skin editor: new **Head** tab (composition preview with draggable body for all 4 directions, scale slider with real measure and ruler, advanced numeric values; scale and offset removed from "Body" and the "Position" tab); **Images** tab with a menu of the files actually present (even empty) and of "drawn for"; **⟳** button that re-reads json and images from disk emptying files no longer present. Compiles in the C# check, not tried on Windows.
- Default skin: added all the placeholder images for the four directions (`left_*`, `down_*`, `up_*`: head, body, two arrows, +), already mirrored/rotated and declared in skin.json.
- Parameters editor: importing a theme from folder or zip, in memory only (disappears on restart).
- Parameters editor, Body tab: body preview with cut lines movable in 1 px steps (2 linked lines or 4 separate), zoom (Fit, +/−, 1:1, Ctrl+wheel), keyboard arrows; synchronised with the numeric fields.
- Imported themes: "Save" writes to the original folder (folder import) or creates next to the zip the folder `meowly_skin_<name>` with skin.json and images.

## Backup and restore (3.2, to be tested on Windows)
- New `Services/BackupService.cs`: **Settings → Data & backup → Backup and restore**. "Create backup…" writes a single `.zip` with `manifest.json`, `config.json` (launchers, items, preferences) and `themes/<id>/` (skin.json + png of imported themes). "Restore backup…" (with "Are you sure?") replaces everything, preferences included, after saving a copy `config.json.backup-<date>` of the current configuration.
- Restored themes go to `%APPDATA%\Meowly\themes\<id>` and are reloaded at every startup (`SkinService.LoadUserThemes`, called before reading the configuration): so an imported skin used by a launcher no longer goes back to "default" on restart.
- Restore accepts only `config.json`, `skin.json` and `.png` in the expected paths (no paths outside the folder), ignores themes with the id of a built-in skin, checks the configuration before touching any file.
- `SkinService.ImportFrom` refactored (`ParseTheme`). Compiles in the C# check (stub); not tried on Windows.

## Quick search (3.2, to be tested on Windows)
- Search field above the bar, after the arrows: filters as you type (name or file name; separators hidden), "No results", Enter = launch the first, Esc = clear, X to empty. The bar stays non-activatable except when you click to type (`Native.SetActivatable`); the filter resets on closing. In vertical the field rotates with the bar.
- `skin.json`: new `search` block (`field`, `clear`, `fontSize`, `paddingLeft`, `paddingRight`, `textColor`) with images and positions **for each direction** (`left`, `down`, `up` blocks). Without a field image the skin has no search. `default` skin: 8 placeholders `[left_|down_|up_]search_field.png` / `search_clear.png`.
- Per-launcher option **"Quick search enabled"** (`searchEnabled`, default yes) in the Launcher tab.
- Skin editor: "Search: field" and "Search: X" images in the Images tab; new **Search** tab (X/Y, text, margins); the **Head** tab composition shows and lets you drag arrows, "+", field and X for each direction (`x`/`y` in the direction block).
- Arrows on the left: if the `left` block gives them `x`/`y` each arrow mirrors itself (`SkinDef.OwnArrowPositions`); otherwise the historical rule stays (block mirrored together).

## Search fixes and robustness (3.2)
- **Crash "'0' is not a valid value for LineHeight"**: it happened with skins without a field image (height 0). Now the field measures are set only if it exists.
- Search is **always horizontal with upright text** even in vertical bars: field and X no longer rotate (the bar counter-rotates only their place); `down_`/`up_` placeholders redrawn upright, default positions beside the bar. In `Skin.Get` in vertical the search images are not rotated.
- Skin loading proof against wrong values: `Clean` (null/text in place of numbers) and `Sanitize` (safe ranges for scale, margins, rows, sizes, delays, search...); a damaged skin -> fallback to `default` (not in editor mode). Body cap/tile protected for tiny images. Editor: empty numeric field = default (before it was ignored if not optional), NaN/infinity rejected.
