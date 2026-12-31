# Exiled's Toolkit settings

Settings live in `BepInEx\config\com.dev.survivallog.exiledtoolkit.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect right away, or edit the file while the game is closed. Delete the file to get the defaults back.

## Interface

| Setting | Default | What it does |
| --- | --- | --- |
| `UiScale` | `100` | How big mod windows, panels and toasts are, in percent, from 75 to 200. Changes show right away in every mod that supports this setting. A window only grows as far as it still fits on the screen, so a big window such as the Mods screen barely gets bigger past about 110. A mod with its own UI size setting uses that setting instead, unless it is set to 0. |
| `HudButtonSize` | `80` | How big the tool buttons on the left of the HUD are, in percent, from 50 to 150. This covers the buttons mods add there and the game's phone and bag buttons. 100 is the normal size. |
| `HudButtonStyle` | `Lamplight` | How the tool buttons on the left of the HUD look, including the buttons mods add there and the game's phone and bag buttons. `Lamplight`: dark brown buttons with each tool's icon in its own colour. `FieldKit`: olive canvas buttons with stitching that press down like keys. `Signal`: dark buttons with each tool's icon lit up in its own colour. `Journal`: cream paper buttons with ink icons and red marks. `ScrapMetal`: steel plates with a rivet and worn orange paint. `NightRadio`: square black buttons with everything in radio green. `ColdSnap`: round slate buttons with ice blue edges. `Classic`: the game's normal grey buttons and icons. |
| `HudIconColours` | `PerTool` | The colour of the icons on the tool buttons. `PerTool` gives each tool's icon its own colour. `One` draws every icon in the same colour: amber in Lamplight, bone white in FieldKit and the main colour of the other styles. Signal always gives each tool its own colour, NightRadio is always green, and Classic always shows the game's normal icons. |
| `HudButtonExtras` | `true` | Gives Lamplight and Signal the extra details of the FieldKit style: buttons that press down like keys, a moving striped bar on a button with something new, stamped number badges and tooltips that look like paper tags. FieldKit always has them and the other styles never do. |
| `ThemeWindows` | `false` | Draws the mods' windows, panels and pop-up messages in the colours of the style picked in `HudButtonStyle`, so everything matches the buttons. Off, or with `Classic` picked, every mod keeps its own colours. The game's windows are not changed. With `Journal`, the lines mods add to the game's dark panels keep their colours, because dark ink could not be read there. |

`UiScale` only changes what mods draw. The game's screens stay the same size.

## Toasts

Toasts are the short notices mods show for a few seconds.

| Setting | Default | What it does |
| --- | --- | --- |
| `Position` | `Hud` | Where toasts appear. `Hud`: to the right of the phone and tool buttons, above the action queue. `TopRight`, `TopLeft`, `BottomRight` or `BottomLeft`: that corner of the screen. |
| `Seconds` | `7` | How long a toast stays on screen, from 1 to 120 seconds. A mod can pick a different time for its toasts. |
| `MaxVisible` | `4` | The most toasts on screen at once, from 1 to 4. Extra toasts wait and show up as earlier ones close. If more than 30 are waiting, the oldest ones are skipped and never show, but mods that keep a toast history still get them. |
| `Enabled` | `true` | Show toasts on screen. When `false`, no toasts show, but mods that keep a toast history still get every one. |

New toasts sit on top of older ones, with the newest in front. While the pointer rests on a toast, its time stops for up to 15 seconds, then it carries on and leaves as usual. Resting the pointer on one of the toasts behind brings it to the front.

With `Hud`, toasts hide while the pointer is on the tool buttons or the speed buttons, so you can read those buttons' tips. Their time keeps running while they are hidden. Over an open window, such as a bench, toasts stay on top of it, and every click goes through them to the window.

## Translations

| Setting | Default | What it does |
| --- | --- | --- |
| `WriteTranslationFiles` | `false` | For translators. Writes `_template.json` to `BepInEx\config\ExiledToolkit\Translations` with every line the mods show, ready to translate. For each translation file already there, and each one that comes with the Toolkit or a mod, it also writes a copy starting with `_update_` that marks the lines that are new or changed since it was made. Written when you turn this on, and each time the game starts while it is on. |
| `Language` | `Auto` | Which language the mods show. `Auto` follows the game's language pack. Pick a language to show the mods in it whatever language the game is in. The game has no French pack, so this is how to get French. Item names and other text from the game stay in the game's language. `Off` shows the mods in English, or in Chinese while the game is in Chinese. The list has every language there is a translation for: `ko-KR` is Korean, `ja-JP` Japanese, `ru-RU` Russian, `fr-FR` French and `es-ES` Spanish. Changes show right away. |

A value outside a setting's range is moved to the nearest end of it.
