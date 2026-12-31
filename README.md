# Exiled's Toolkit

A shared library for my Survival Log mods. Install it when another mod says it needs it. On its own it only changes the look and size of the phone and bag buttons on the HUD.

Right now the Toolkit gives mods ten things:

- Toasts. A toast is a short notice that shows up next to the tool buttons on the left of the HUD, stays a few seconds, and goes away by itself. Mods that use the Toolkit show their messages this way instead of each drawing their own.
- Live settings. When you change a setting in the Mod Manager, mods can apply it while you play, without restarting the game.
- One shared Mods button in the inventory toolbar, which holds the actions mods add there.
- Tidy tool buttons. Once mods add enough buttons that the column on the left of the HUD would get taller than four, the buttons go into columns of four.
- Tidy phone apps. Apps that mods add to the phone go into the dock at the bottom, after the game's apps.
- One UI size setting that makes the windows and panels of every mod that supports it bigger or smaller.
- Typing that stays in the text box. While you type in a mod's text box, the keys don't open panels or move the camera.
- Buttons in the pause menu and title screen. Mods add them through the Toolkit, and the menu shrinks its buttons and text just enough to keep every one on the screen.
- The reward editor that New Loop Plus' Talents tab and More Rewards' Rewards tab share, with search and a table of each reward's levels.
- Change reports. Mods can tell the Mod Manager what they change in the game, so it can show when two mods change the same thing.

## Features

- **Next to the HUD**: toasts sit to the right of the phone and the other tool buttons, above the action queue, and move with them if the screen size changes. You can put them in a screen corner instead. Each toast has a thin coloured edge that shows what kind it is (info, success, warning or error).
- **Compact**: small boxes in the game's colours and font, with long text cut to two lines. They stay 7 seconds by default, and you can change that with `Seconds`.
- **Stacked**: several toasts lie on top of each other with the newest in front and the older ones peeking out behind, so they take about as much room as one. Rest the pointer on one behind to bring it to the front and show more of its text (up to six lines).
- **Out of the way**: toasts never take keyboard focus. Only the boxes themselves catch the mouse, and the rest of the screen works as normal. They hide while the pointer is on the tool buttons or the speed buttons, so you can read those buttons' tips. Over an open window, such as a bench, they stay on top of it, half see-through, and every click goes through them to the window.
- **Hover to hold**: while the pointer rests on a toast, its time stops for up to 15 seconds. When you move away, it picks up where it left off.
- **Click to open**: when a mod gives a toast something to open, clicking the toast opens it. The small x closes a toast without opening anything.
- **Repeats merge**: if the same notice comes in again while the first one is still showing, no new box appears. The first one counts up instead (x2, x3, ...) and its time starts over.
- **A limit on how many show**: at most 4 toasts show at once by default, and you can change that with `MaxVisible`. The rest wait their turn and appear as earlier ones close. If more than 30 are waiting, the oldest ones are skipped and never show, but mods that keep a toast history still get them.
- **Tidy tool buttons**: the column of buttons on the left of the HUD (the phone, the bag and the buttons mods add there) never gets taller than four buttons. The rest go into a second column to its right, top to bottom, then a third. The phone and bag stay where they always are, and toasts move right to make room for the extra column.
- **Tidy phone apps**: apps that mods add to the phone go into the dock at the bottom, after the game's apps, in rows of four. Without the Toolkit they stack up in the middle of the home screen.
- **Bigger or smaller mod windows**: `UiScale` makes mod windows, panels and toasts anywhere from 75% to 200% of their normal size. Changes show right away, without a restart. A window only grows as far as it still fits on the screen. A mod with its own UI size setting uses that setting instead, unless it is set to 0.
- **Bigger or smaller tool buttons**: `HudButtonSize` makes the HUD's tool buttons anywhere from 50% to 150% of their normal size. It starts at 80%.
- **A new look for the tool buttons**: `HudButtonStyle` changes how the HUD's tool buttons look, including the buttons mods add and the game's phone and bag. Pick Lamplight (dark brown, each tool's icon in its own colour), FieldKit (olive canvas that presses down like a key), Signal (each tool lit up in its own colour), Journal (cream paper and ink), ScrapMetal (steel and orange paint), NightRadio (black and radio green), ColdSnap (slate and ice blue) or Classic (the game's normal look). The phone, the bag and the buttons of Trap Hub, Package Bank, Field Guide, Farm Hub, Defense Manager, Machines, Power Manager and Storage Hub get new icons. `HudIconColours` and `HudButtonExtras` let you adjust the look further. Turn on `ThemeWindows` and the mods' windows, panels and pop-up messages take the same colours. Changes show right away.
- **Typing stays in the box**: while a text box in any mod's window has the keyboard, the game's hotkeys and camera keys are off. Typing "p" in a search box doesn't take a photo, and WASD doesn't move the camera. Click the world, or anywhere outside the box, to give the keys back to the game.
- **Pause menu that always fits**: buttons that mods add to the pause (Esc) menu and the title screen look like the game's buttons. When there are more than the screen has room for, the menu's buttons, gaps and text shrink just enough to keep Save & Exit on screen, down to half size. Past that, the button list scrolls. A menu that already fits stays at its normal size.
- **Kept through reloads**: if the game's web interface reloads, the toasts on screen come back with the time they had left.
- **Upgradable furniture**: mods can add furniture you improve with materials, piece by piece. They all use the same upgrade screen, which shows each upgrade's cost, what you have, what it changes and a picture of the piece with it.
- **Translations**: if you play with a community translation pack, mods built on the Toolkit show their text in your language too, once someone has made a translation file for them. See [Translating the mods](#translating-the-mods).

On its own, the Toolkit adds nothing to your save, and it does not edit game files. A mod with furniture you can upgrade has the Toolkit keep each piece's upgrades in your save. The game loads that save fine without the mods, and the piece turns into a normal game one.

## Known issues and limits

- With no window open, you can't click a game button under a toast until the toast goes away. Next to the HUD there is usually nothing under them. If toasts are in your way, move them with `Position`.
- Over an open window, you can't hover a toast to hold it or click it, because its clicks go to the window. It leaves after its usual time.
- In the new button styles, a button from a mod the Toolkit doesn't know keeps its own icon, tinted amber.
- `UiScale` only changes what mods draw. The game's screens stay the same size, and a mod's windows follow the setting only once that mod supports it.

## Requirements

- Survival Log 1.3.26018. Built and tested on this version. A game update can break it until the mod is updated.
- The [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12), the BepInEx 6 (IL2CPP) build for the game.
- Using Mod Manager? Update it to 0.14.1 or newer together with this Toolkit. Older Mod Manager versions lose their Mods screen with Toolkit 0.19.0 and newer.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Download `ExiledToolkit-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61).
3. Extract the zip into the game folder (the folder with `SurvivalLog.exe`). It holds a `BepInEx` folder, so the DLL lands in the right place. When asked, merge the folders. The result should be:
   `C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\ExiledToolkit.dll`

## Uninstall

Remove every mod that needs the Toolkit first, because they won't load without it. Then delete `ExiledToolkit.dll` from the `BepInEx\plugins` folder. For a clean slate, also delete `BepInEx\config\com.dev.survivallog.exiledtoolkit.cfg` and `BepInEx\exiled-toolkit.log`.

## Configuration

Settings live in `BepInEx\config\com.dev.survivallog.exiledtoolkit.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect right away, or edit the file while the game is closed. Each setting in the cfg file is explained in English and Simplified Chinese. See [CONFIG.md](CONFIG.md) for every setting.

## Translating the mods

The game can show other languages through community translation packs, but those packs only cover the game's text. Mods built on the Toolkit read a second kind of file for their text, in `BepInEx\config\ExiledToolkit\Translations`. The Toolkit reads every file whose `"language"` fits the pack you use, so a `ko-KR` file and a `ko` file both work for a `ko-KR` pack. Where both translate the same line, `ko-KR` wins. With the game in English or Simplified Chinese, the mods show their English or Chinese text and no file is read, unless you pick a language in the `Language` setting.

The `Language` setting picks which language the mods show. `Auto` follows the game's language pack. Pick a language code, such as `fr-FR`, to show the mods in it whatever language the game is in. The game has no French pack, so this is how to get French. Item names and other text from the game stay in the game's language. `Off` shows the mods in English, or in Chinese while the game is in Chinese. The list has every language there is a translation for, and changes show right away.

To make one:

1. Turn on `WriteTranslationFiles` in the Toolkit's settings. It writes `_template.json` to that folder with every line the mods you have installed show.
2. Copy it to a name of your own, such as `ko-KR.json`, and set `"language"` to your pack's code. Fill in `"name"` and `"author"` too.
3. For each line, write your translation in `"text"`. Keep every `{0}`, `{1}` and so on, since the mod puts a number or a name there. Leave a line's text empty to show it in English.
4. A line whose key ends in `.Many` is about a count. If your language has more than one plural form, give each in `"counts"`, keyed `zero`, `one`, `two`, `few`, `many` or `other` as in Unicode's plural rules. The count goes where `{0}` is. Some counts have a decimal, such as 1.5 days. Unicode's rules give the form for those too (in most languages it is `other`).
5. Restart the game. Files are read once, the first time the game shows your pack.
6. When you're happy with it, send it to me: message `exiled.dev` on Discord, or post it in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb). I add it to the Toolkit, so everyone who plays in your language gets it with the next update, and your name goes in the changelog.

Translations you already have:

- Korean (`ko-KR`), Japanese (`ja-JP`), Russian (`ru-RU`), French (`fr-FR`) and Spanish (`es-ES`), for Exiled's Toolkit and my other mods. Each mod comes with its own. These are machine translations, so some lines may read a little off.

A file with `"machine": true` is a machine translation. A translation without that line wins over it, line by line, so a file with only the lines you fixed is enough. If you fix lines in one of these, send me your file and your name goes in the changelog.

Your own file always wins over the translations the mods come with. For a line both translate, the mods show yours. With `WriteTranslationFiles` on, each translation a mod comes with also gets an update copy, such as `_update_from_FloorPlan_ko-KR.json`, so you can pick up where its translator left off. It has only that mod's lines.

The Toolkit checks every file when it reads it. A line that would break a mod (a missing `{0}`, a text tag the game doesn't allow) is left out, and the reason goes in `_report.txt` in the same folder. The log line `mods shown in ko-KR: ...` says how many lines it found.

When the mods change, start the game with `WriteTranslationFiles` on. Next to each of your files you get `_update_<your file>`: a line with `"status": "new"` needs translating, `"changed"` means the English changed (your old text is in `"was_text"` and the old English in `"was"`), and `"removed"` means no mod uses it any more. Files whose names start with `_` are never read as translations.

## Troubleshooting

Tested on Survival Log 1.3.26018 with BepInEx `6.0.0-be.788`.

Check `BepInEx\LogOutput.log` for `===== Exiled's Toolkit 0.36.0 started`. A few lines below it, `toasts shown ...` tells you whether toasts are shown, where they appear, how long they stay and how many show at once. That line is written again whenever one of those settings changes. `mod windows drawn at ...%` gives the UI size and `HUD buttons drawn at ...%` gives the button size. Both are written again on every change. A mod with its own UI size writes `<mod> windows drawn at ...%` when it sets it. Once the game's interface is up, `toast script sent to the web UI` means toasts can appear. The same lines are in `BepInEx\exiled-toolkit.log`, which survives restarts.

If no toasts appear, check that `Enabled` is `true` in the config, then look in `BepInEx\exiled-toolkit.log` for a line starting with `could not`.

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). You can also leave a comment on the Nexus page. When reporting a bug, attach `BepInEx\LogOutput.log` and `BepInEx\exiled-toolkit.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

A Survival Log wiki with detailed documentation for all of my mods is coming soon.

## For mod authors

Add a hard dependency so BepInEx loads the Toolkit first, and reference `ExiledToolkit.dll`:

```csharp
[BepInDependency("com.dev.survivallog.exiledtoolkit")]
```

Show a toast from any thread. It appears from the next frame:

```csharp
using ExiledToolkit;

Toasts.Show(new ToastRequest("Storage Hub", "Put away 12 items")
{
    Body = "Fridge: 5\nShelf: 7",
    Kind = ToastKind.Success,
    OnClick = () => OpenStoragePanel(),
});
```

`ToastRequest(Source, Title)` also takes:

| Property | What it does |
| --- | --- |
| `Body` | Optional second text. Line breaks are kept. |
| `Kind` | `Info` (default), `Success`, `Warning` or `Error`. Sets the edge colour. |
| `Icon` | Optional image path, as the game's web interface would load it. |
| `OnClick` | Runs on the game's main thread when the player clicks the toast. The toast then closes. An exception is caught and logged. |
| `Seconds` | This toast's time on screen, 1 to 120. Default: the player's `Seconds` setting. |
| `Key` | A toast with the same key replaces the one showing in place. Use it for progress ("Organizing 2/3"). |
| `Items` | Optional list of `ToastItem(Label) { Icon, Count }`, shown as small chips (picture, name, amount) while the player hovers the toast. At most 12 show, and items without a label are skipped. |

Text is always shown as plain text, never as HTML.

At most `MaxVisible` toasts show at once and the rest wait. If more than 30 are waiting, the oldest waiting ones are dropped from the screen without ever showing. `Toasts.Raised` still fires for them, so a history keeps them.

`Toasts.Show` returns a `ToastId`. A toast identical to one still showing or waiting (same source, title, body, kind, icon and items) merges into it: you get the earlier toast's id, the count goes up, its timer restarts, and the newest `OnClick` replaces the old one.

`Toasts.Raised` fires on the main thread for every call, shown or not (even with `Enabled` off), with a `ToastRecord`: id, source, title, body, kind, icon, time (UTC), whether it has a click action, the count, and `IsMerge`. Use it to keep a history.

`Toasts.Activate(id)` runs a toast's click action as if it was clicked, also after it has left the screen. The Toolkit keeps the actions of the 500 most recent toasts that have one. For older toasts it returns `false`.

### Live settings

`LiveSettings` applies your settings while the game runs, so a change in the Mod Manager (or anything else that sets the value) takes effect at once instead of at the next start. Watching a setting also tells the Mod Manager that it applies live, so it does not show a restart warning for it.

```csharp
using ExiledToolkit;

var speed = Config.Bind("General", "Speed", 1.5f, "...");
LiveSettings.Watch(speed, value => Mover.Speed = value);

var width = Config.Bind("Panel", "Width", 400, "...");
var height = Config.Bind("Panel", "Height", 300, "...");
LiveSettings.Watch(() => Panel.Resize(width.Value, height.Value), width, height);
```

- The apply runs once at once, on the thread that calls `Watch` (usually from `Load`), so it can replace your first read of the value. If it touches game objects that do not exist yet, check for them in the apply.
- After that it runs on the game's main thread, at the next frame after a change, from whatever thread the change came. Several changes in one frame make one call, so "Reset all" costs one apply. With the second form, read every entry inside the apply.
- An apply that throws is logged to `BepInEx\exiled-toolkit.log` and does not stop other mods.
- `Watch` returns an `IDisposable`. Dispose it to stop watching. Most mods watch for the life of the game and never dispose it.
- An apply that sets one of its own watched settings runs again at the next frame, not in a loop inside one frame.

Without the Toolkit, a setting can say how it applies with a tag the Mod Manager reads. See the Mod Manager's README, "For mod authors".

### World rules

A setting can be a world rule: a world (a save) sets its own value, and every other world, and the cfg, keep the global one. Tag the setting with the plain string `ModManager.WorldRule` and watch it with `LiveSettings`. That is all a mod does. No reference to anything else is needed, so the tag is harmless when nothing uses it.

```csharp
var days = Config.Bind("Restock", "Days", 3, new ConfigDescription("...", null, "ModManager.WorldRule"));
LiveSettings.Watch(days, value => Restock.Days = value);
```

- Bool, int, float, double, enum (not flags) and text settings can be world rules. A text setting with a fixed list of choices is a choice. One without holds a number, and a world value that is not a number is refused. A tagged setting of another type, or one not watched live, is not a rule. A setting of another type is also named in the log.
- When a world starts, each rule it sets takes the world's value, and your watcher runs as for any change. When it closes, the global value comes back. The cfg always holds the global value, so a crash mid-world leaves nothing to clean up.
- While a world sets a rule, a change to it from anywhere (the Mod Manager, your mod) is a change to that world's value.
- The world's values are kept by the mod that starts the worlds (Customizable Difficulty keeps them in the save). It calls `WorldRules.Begin(values)` at a world start and `WorldRules.End()` at its close, and stores what `WorldRules.WorldValueChanged` reports. A world stores each value as a whole number: bool as 0 or 1, int as is, float, double or number text times 1000, a choice as its place in the list. `TryEncode` and `TryDecode` convert values to and from these numbers.
- For a settings screen: `IsRule`, `IsSetByWorld`, `GlobalValue`, `SetWorld`, `ClearWorld` and `SetGlobal`. Values are serialized as in the cfg.

### Item settings

The Mod Manager draws item pickers for string settings tagged `ModManager.Control=ItemList` (`"1203,7"`) or `ModManager.Control=ItemCounts` (`"1203:5,7:2"`). `ItemValues` reads and writes those strings:

```csharp
using ExiledToolkit;

var blocked = Config.Bind("Loot", "Blocked", "", new ConfigDescription("...", null, "ModManager.Control=ItemList"));
var kit = Config.Bind("Start", "Kit", "1203:5,7:2", new ConfigDescription("...", null, "ModManager.Control=ItemCounts"));

LiveSettings.Watch(blocked, value => Loot.Blocked = ItemValues.ParseList(value).ToHashSet());
LiveSettings.Watch(kit, value => Start.Kit = ItemValues.ParseCounts(value));   // ItemCount(Id, Count) each

kit.Value = ItemValues.FormatCounts(new[] { new ItemCount(1203, 10) });
```

- `ParseList` gives the ids in order, each once. `ParseCounts` gives each item with its amount. An item listed twice keeps its first amount.
- Parsing never throws. An entry that is not a whole number of 0 or more, or an amount under 1, is skipped, so a .cfg edited by hand cannot break your mod.
- `FormatList` and `FormatCounts` write the plain form the Mod Manager saves, leaving out negative ids, amounts under 1 and repeats.

### Reporting changes

Toolkit 0.25.0 and newer. Harmony keeps a list of every mod's patches, so the Mod Manager can tell when two mods patch the same game method. It can't see the rest of what a mod changes. Report those changes through `Claims` and the Mod Manager can find two mods changing the same thing:

```csharp
using ExiledToolkit;

Claims.AddedRows(Guid, "Config_Item", new[] { 910001, 910002 });        // new rows, by id
Claims.Wrote(Guid, "Config_Item", 1203, "StackLimit", 40);              // a value written into a row
Claims.AddedTo(Guid, "Config_ShopFurniture", 1, "ItemIdList", new[] { 910001 });   // your own entries added to a list other mods add to too
Claims.Hooked(Guid, typeof(PowerManager), "CalcSolarOutput");           // a native hook Harmony doesn't know about
Claims.ChangedBytes(Guid, typeof(SurvivalResultsManager), "SettleDailySurvivalPoints", 0x2a, 3);   // 3 bytes of machine code, 0x2a from the method's start
```

- The table is the row class's name (`Config_Item`). A row id can be a number or text; both are written as text, so `910001` and `"910001"` are the same row. A field is the property's name.
- Report a change when you make it, and take it back when you undo it (a feature turned off): `RemovedRows`, `PutBack`, `TookOut`, `Unhooked`, `RestoredBytes`. A second `Wrote` or `AddedTo` on the same field replaces your first.
- Use `AddedTo` instead of `Wrote` when you keep what a list or text held and add your own entries to it, like a shop's stock or a line added to a description. Two mods that each add their own entries don't clash, so the Mod Manager doesn't flag them, but it does flag a mod that writes the whole field after you added yours, since that can drop them. Pass the entries you added, not the whole list. Toolkit 0.28.0 and newer.
- Reporting changes nothing in the game. The Toolkit only keeps the list. `Claims.All()` gives a copy. Of two mods that wrote one field, the one whose `FieldClaim.Order` is higher wrote last, so its value is the one in the table.
- Safe from any thread. A blank name throws, and so do bytes with a negative offset or a length of 0. Both are mistakes in the mod.
- A method is named by its type's short name and its own (`PowerManager.CalcSolarOutput`), the way the Mod Manager names Harmony patches. That lets the Mod Manager tell when one mod hooks a method that another mod patches with Harmony. `Claims.MethodName(type, method)` gives that name.

### Shared helpers (C#)

Toolkit 0.19.0 and newer. The plumbing most mods used to carry their own copy of, in three namespaces: `ExiledToolkit.Web` (the game's web view), `ExiledToolkit.Game` (game reads, hooks, keys and clicks) and `ExiledToolkit.Kit` (plain helpers). They sit outside `ExiledToolkit` so a mod that still has its own copy of a helper keeps compiling until it deletes it. Everything here is for the game's main thread unless it says otherwise.

#### Page messages

`PageInbox` catches the messages your page script sends (`vuplex.postMessage("slmod|farmhub|open")`) before the game sees them. The Toolkit has the one Harmony hook on the game's message handler, so don't hook `HandleMessageEmitted` yourself.

```csharp
using ExiledToolkit.Web;

var mailbox = PageInbox.Listen("slmod|farmhub|");                       // drain it yourself each frame
while (mailbox.TryTake(out var message)) Handle(PageCommand.Parse(message));

PageInbox.Listen("slmod|vitals|tab|", "slmod|vitals|hud|");             // one mailbox, two prefixes
PageInbox.Listen("slmod|machines|timer|", message => TimerPage.AskInstall());   // a handler, called on the main thread
```

- A message goes to the mailbox with the longest prefix it starts with, whichever mod listened first. A message no mailbox takes goes on to the game. The message you get is whole, prefix included.
- `Listen` with a prefix that already has a mailbox gives that mailbox. Several prefixes make one mailbox. Prefixes that already belong to two different mailboxes are refused (`ArgumentException`), and so is an empty prefix.
- A handler runs on the main thread in the Toolkit's update of the frame after the message came. One that throws is logged once and does not stop the others. A later handler for the mailbox replaces the earlier one.
- `TryTake(out message, out arrivedAt)` also gives when it arrived, a `Stopwatch.GetTimestamp()` reading taken on the web view's thread. `HasWaiting` says whether anything waits (any thread). `PageInbox.IsListening` is false when the hook could not go in.

#### Page script

`WebPage` keeps your embedded page.js in the game's web UI. `WebUi.TryRun(js, out failure)` runs one script in the root document, false when there is no web view yet.

To get the script's result back (0.20.0 and newer), pass a `ReplySlot`: `WebUi.TryRun(js, replies, out failure)` opens a call only when the script goes out, and `replies.Take()` on a later frame gives the result (null is `""`). A mod that sends every frame can instead make one `Il2CppSystem.Action<string>` and pass it each time: `WebUi.TryRun(js, onResult, out failure)`. A result comes on the web view's thread, not the main one.

```csharp
using ExiledToolkit.Kit;
using ExiledToolkit.Web;

var page = new WebPage(typeof(Plugin).Assembly, "FarmHub.page.js", "window.__slfarmhub", "slmod|farmhub|noscript", log.Write)
{
    Words = isChinese => PageWords.Script(isChinese),   // optional
    CheckOffset = 0.6,                                    // optional
};

page.KeepInstalled(Clock.Now);       // every frame: probes every 2 seconds
page.Install();                      // when your page answers "noscript": the web view reloaded
page.Call("open(" + viewJson + ")"); // window.__slfarmhub.open(...), or "noscript" when the script is missing
page.Run("window.__slfarmhub&&window.__slfarmhub.close()");
```

- The probe (`Probe`) is silent while `global` exists and sends your noscript message when it does not. Send it with `KeepInstalled(now)`, any clock in seconds. It probes on a steady beat of `CheckSeconds` (2), starting `CheckOffset` seconds after the first call, and a long stall starts the beat again.
- `Install()` sends the resource, then each of `ExtraResources` after it (`"\n;"` between them), and logs `page script sent to the web UI` (`Name` replaces "page"). It throws `InvalidOperationException` when a resource is not embedded.
- `ToolkitScripts` are scripts from the Toolkit itself, sent ahead of yours so they are there when it runs. `WebPage.Editor` is the reward editor New Loop Plus' Talents tab and More Rewards' Rewards tab share: `window.ExiledEditor.make(T)` gives a tab its own effect list, effect and icon pickers, level and text editors, and `editorCss(className, ownLines)` for the styles. `T` is the tab's side, filled in before anything is drawn. Toolkit 0.24.0 and newer. From 0.26.0 it also has the search box (`searchHtml`, `onSearchKey`, and `listIds`, which filters by `T.st.q`), and `fitHeight` and `watchHeight`, which size the list and the editor to the Mod Manager's pane: call `fitHeight` after each redraw and `watchHeight` when the tab shows. Call `watchPresses` when the tab shows too, and use `renderAfterChange` instead of your own redraw after a field's change event. It waits until the mouse button is up, so the click that left the field still works, and it puts the cursor back where it was. From 0.27.0 it has `keepSelectionInView`, which closes or moves the open reward when the view no longer holds it: call it after the tab changes its view or reloads its list. From 0.28.1, set `T.levelsAddUp` when each level adds to the ones below it. The levels table then shows what each level gives in total, and `addsUp(e)` and `totalText(e, level, zh)` give you the same for your own tables. From 0.29.0, set it before you call `make`: a few effects read as a raise per level there, new effects start at the same number on every level, and the card text from level II on names the total. `plainDesc(e, level, zh)` is the card text without the total. From 0.30.0, `gameCardsHtml(f)` draws what the game's cards say about effect `f` and `RAW_NOTE` is the note for an effect with no name. Give each game reward in `T.st.byId` a `levelText` (the game's numbers per level) and the cards show it. From 0.40.0 the editor's words come from the Toolkit, keyed by their English, and `WebPage` sends them, with `WebPage.Text`, to any page that has `WebPage.Editor`. The builders (`num`, `pct`, `neg`, `hours`, `pick`) and `fx` take the English alone and find the Chinese there. On screen, `L(en)`, `Lf(en, ...)` and `Ln(one, many, n)` show a line in the player's translation pack when it has one. For the game's files, `say(zh, en, ...)` gives the English or the Chinese and never the pack's, since the game reads only those two. From 0.41.0 a tab can keep its words in C# too. Set `EditorTab` on your `WebPage` to an `EditorTabWords`: the lines it shows on screen, the lines it writes into the game's files, and its counts, with the place on the page that holds them. The page gets their Chinese ahead of your script, and a translation pack's words for the lines on screen. Hand that object to the editor as `T.words` before you call `make` (the editor's `version` is 3 or more), and `L`, `Ln`, `say`, the builders and `fx` find your lines the same way they find the editor's.
- With `Words` set, a `Call` sends the words first whenever the page lacks them or holds the other language's: after `Install`, after `ForgetWords()` (call it when the page says it installed itself afresh), and when the game's language changes. Words that did not reach the page go with the next call.
- `Call` and `Run` return false when there is no web view or the script failed. A failure is logged once, as `could not run the page script in the web UI (reported once): ...`. `HasWebView` is whether the last run found the web view. `Global` and `NoScriptReply` are there for calls you build yourself.
- `JsText.Literal(text)` turns any text into a JavaScript string literal that cannot break out of the script (null is `""`). `JsText.Object(entries)` turns key and value pairs into a JavaScript object the same way (0.41.0 and newer).

#### Mod log

`ModLog` writes each line to the BepInEx log (a `could not hook` line as an error) and to your own file under the BepInEx folder, which survives restarts. A Toolkit worker thread writes every mod's file, so logging never waits on the disk. The lines still waiting are written when the game closes. You can call it from any thread.

```csharp
using ExiledToolkit.Kit;

var log = new ModLog(Log, "farm-hub.log") { MaxFileBytes = 2_000_000 };
LiveSettings.Watch(diagnostics, isOn => log.IsFileOn = isOn);
log.Write("loaded");
log.WriteFileOnly("a detail too many for the console");
```

- `IsFileOn` (default on) turns the file copy off, and the BepInEx log still gets every `Write`. `MaxFileBytes` above 0 moves a full file to `<name>.1` and starts it again. `Flush()` writes the waiting lines now, on your thread. `Path` is the file's full path.
- 0.20.0 and newer: `WriteError(message)` logs any line as an error, so the Mod Manager shows the mod red. `StartFresh()`, called once before the first line, moves the old file to `<name>.1` for a log that is only about this game start (with `MaxFileBytes` set, a rollover later in the same start overwrites that `.1`). `WritesAtOnce = true` writes each line on your thread before `Write` returns, so a crash cannot lose the last lines. It is slower, so keep it for a log that looks for what crashed the game.
- `LogLines` is the queue behind it, if you write a file of your own: `Add(atUtc, message)` from any thread (true when the writer needs waking), `Take()` on one writer thread gives every waiting line, stamped in local time, or null.

#### Hook failures

`HookFailure.Prefix` is `could not hook`. Start every log line about a hook that could not be placed with it: the Mod Manager reads those lines as a sign the mod may need an update after a game update. `HookFailure.Is(line)` checks one.

`PatchKit` places your own hooks with that wording, and logs failures from inside a hook without flooding the log:

```csharp
using ExiledToolkit.Game;

var hooks = new PatchKit(harmony, log.Write);   // maxLoggedFailures: 1 by default
hooks.Patch(typeof(CropHooks), typeof(Plant), "Grow", postfix: nameof(CropHooks.AfterGrow), done: "crops grow faster", consequence: "crops grow at the game's speed");
// in the hook's catch:
hooks.Fail("speeding up a crop", ex);
```

- `Patch(hooks, type, method, parameters, prefix, postfix, finalizer, done, consequence)` returns whether the hook went in, and logs `done` or `could not hook Type.Method, consequence: why`. Give `parameters` to pick one overload. `PatchOrThrow` does the same without logging and throws instead.
- 0.20.0 and newer: `Patch(hooks, type, method, parameters, priority, ...)` places every hook given at a Harmony priority (`Priority.First`, `Priority.Last` and the rest), for a hook that must run before or after other mods' hooks. `Patch(target, name, hooks, ...)` hooks a `MethodBase` you found yourself (a getter, an overload picked by return type), and a null `target` is logged as `could not hook <name>`, so a lookup that comes back empty after a game update shows like any other failed hook. Without a priority, a hook's own `[HarmonyPriority]`, `[HarmonyBefore]` and `[HarmonyAfter]` still apply. A priority you give replaces them.
- `Fail(doing, ex)` logs `failed <doing> (reported once): ...`, or `(logged 2 of 3)` with a higher `maxLoggedFailures`, then stays quiet for that `doing`. It works from any thread and never throws.

#### Window keys and clicks

The Toolkit has the one hook on the game's hotkeys (`HotKeyManager.Update`) and the one on where clicks go (`WebUILayer.ValidateRaycast`), so don't patch either yourself.

```csharp
using ExiledToolkit.Game;
using ExiledToolkit.Web;

InputGate.Opened("FarmHub.window");   // hotkeys held back, every click to the web UI
InputGate.Closed("FarmHub.window");   // both let go; hotkeys stay off through the next frame, so the closing Esc is not seen twice

HotkeyGate.Hold("FarmHub.menu");      // only the keys, say for a dropdown
HotkeyGate.Release("FarmHub.menu");
ClickRouting.Capture("FarmHub.picker", true);

var keyboard = new WebKeyboard();     // one per window
keyboard.Claim();                     // your page says a text field took focus
keyboard.Release();                   // and that it let go
```

- Each holder holds and lets go under its own name, so two mods never release each other's hold. Holding twice under one name is one hold. `HotkeyGate.IsHeld` and `ClickRouting.IsCapturing` say whether anyone holds now.
- A hold stays until its holder lets go. Let go on every path that takes your window away: your own close, a reload of your page (your page script starts over and sends its ready message again), a load and a quit to the title. A hold that is never let go keeps the game's hotkeys off, and a capture keeps every click going to the web UI.
- `WebKeyboard.Claim` sends the keyboard to the web UI and turns on the system's input method, so Chinese can be typed. `Release` gives the keyboard back as it was found and turns the input method off. `IsClaimed` is true in between. The Toolkit already keeps the game's keys off while any text box has the keyboard (see Typing).

#### Hotkeys

```csharp
using ExiledToolkit.Kit;

var key = Config.Bind("Keys", "PanelKey", KeyCode.None, "...");   // a key with a button too starts unbound: Hotkey.DefaultKey
if (Hotkey.Fires(key.Value != KeyCode.None, () => Input.GetKeyDown(key.Value), () => Typing.IsActive)) Toggle();
if (KeyGate.Fires(key.Value, KeyCode.None, Input.GetKeyDown, () => Typing.IsActive)) Toggle();
```

Both ask for the press only for a bound key and for typing only on a press. `KeyGate.Fires(isBound, isPressed, isTyping)` takes the press already read.

#### Game reads

```csharp
using ExiledToolkit.Game;

var config = GameSingleton.Existing<ConfigManager>();     // null until the game made it
if (!GameSingleton.IsCreated<GameSaveManager>()) return;   // allocates nothing
var isChinese = GameLanguage.IsChinese();                  // false (English) when unknown
var name = GameNames.ItemName(config, 1203) ?? "Item 1203";
var save = SaveSlot.CurrentKey();                          // the save's file name, or null
var frame = UnityFrame.Count();                            // Time.frameCount without boxing
```

- `GameSingleton.Existing<T>()` never makes a singleton. A singleton made by a read before the game makes it would be built too early and would answer the game's events twice for the rest of the session. `Pointer<T>()` is its native address, or zero before the game makes it. A new address means a new singleton.
- `GameLanguage.Key()` is the game's language key, empty when unknown, for caches of names read from its tables.
- `GameNames.ItemName(config, item)` and `ItemName(config, configId)` give an item's name as the game shows it: the text for its name key, else its local name, else the key, or null when it has none. By id it reads the table itself, since the game's getter logs an error for every id it lacks. `Translate(config, key)` is the game's text for any key in the language it shows, and `Translate(config, key, language)` in the one you pick. Both are null when the table has no text for it. `NonEmpty(text)` is null for blank text. None of them throws.
- `FurnitureFacts.Lines(config, furnitureId)` says what a furniture does, as label and value pairs in the language the game shows: its size, what each action on it gives and costs you ("Do Yoga", "Morale +12, Stamina -10 (Daily)"), and its power, storage, rest and defence numbers. `FurnitureOf(config, itemId)` is the furniture an item places, or 0. Toolkit 0.53.0 and newer.
- `RawDictionary` (a game `Dictionary<long, reference>`) and `RawList` (a game `List<reference>`) read a big collection straight from its memory for a hot walk: `Learn(class)` once, then `TryOpen(object, ...)` every walk, and fall back to the interop path when it returns false. The pointers are good only within that frame.

#### Tagged storage

0.31.0 and newer. `TaggedStorage` puts items away the way the player's robots would: only into home storage whose tags (or material rack slots) ask for the item, best match first. A storage with no tags, or tags for other things, is never used, so a mod never fills a box the player keeps for something else. What doesn't fit goes into the shopping bags by the front door, or stays where it is, as you ask. Call it on the main thread.

```csharp
using ExiledToolkit;
using ExiledToolkit.Game;

var storage = new TaggedStorage(log.Write);

var result = storage.Move(itemId, fromOwnerId, TaggedPut.NoRoom.ShoppingBag);   // a stack that exists
var made = storage.Add(1203, 4, TaggedPut.NoRoom.WaitForRoom);                  // new items, made in storage
var where = storage.Rank(1203);                                                 // tagged storages, best first
var boxes = storage.Storages();                                                 // every home storage, its tags and how full it is
var bagged = storage.ShoppingBagStacks();                                       // what sits in the shopping bags, and the tags that would take it

foreach (var part in result.Parts) log.Write($"{part.Count} to {part.Name}");   // Stored, ShoppingBag or Waiting
if (result.Reason == TaggedPut.Reason.NoTaggedStorage) { /* no storage is tagged for it */ }
```

- `Move` moves the whole stack and keeps its freshness and uses. A `Waiting` part is still at `fromOwnerId`.
- `Add` makes the items fresh, the way the game makes a new item. A `Waiting` part from `Add` was never made, so put something you must not lose in a bag first and `Move` it from there.
- `Rank` doesn't check room. The game can only check room for an item that already exists, so `Move` and `Add` find out by trying.
- The shopping bags are only offered at home, and the game makes a bag when something first goes into it. The neighbor's basket, the drone bay and storage the game leaves out when it counts your items are never used.
- Repeated names are numbered ("Wooden Box", "Wooden Box 2"), the same way for every item.
- `Storages` lists every storage `Move` and `Add` can pick, with the same names they report. `UsedCells` of `TotalCells` is the fill the game shows over the storage. A material rack's `Tags` is empty, since it ranks by its slots.
- Each stack from `ShoppingBagStacks` lists the tags the game's tag picker would file it under, and `Bag` says which of the two bags it's in. `HasStorage` says whether a home storage is tagged for it right now. `TagsOf(itemId)` gives the same tags for a new one of any item, and `TagName(tagId)` is a tag's name in the game's language.
- Nothing throws. A failed game call is logged once and counts as nothing moved. `Reason.NotReady` means no save was loaded or the item wasn't where you said.

#### Game keys

```csharp
using ExiledToolkit.Game;

var key = GameKeys.KeyFor(HotKeyAction.Backpack);   // KeyCode.None when it has none or the game hasn't made its settings yet
foreach (var game in GameKeys.All()) Log(game.Label + ": " + game.Key);
```

- Toolkit 0.25.0 and newer. The keys the player bound in the game's key settings. Each one is read once and kept until the game saves its settings, so asking every frame costs nothing. Nothing is read before the game makes its settings.
- `All()` lists every action that has a key, with its name as the game's settings show it (`Label`, in the game's language) and whether it is a mouse button.
- The game checks its keys without looking at Ctrl, Shift or Alt, so a mod's Ctrl+F also presses the game's F.

#### Web icons

```csharp
using ExiledToolkit.Web;

_iconScan = WebIcons.StartScan();                                    // once, at load, on the main thread
if (_iconScan.IsCompleted) log.Write(_iconScan.Result.Note);         // later, from the main thread
var src = WebIcons.Icons.Resolve(item.WebIcon) ?? WebIcons.Icons.Resolve(item.Icon);   // "Res/Food/x.png", or null
```

- The game's web icon folder (about 1800 files) is walked once for every mod, on a worker thread. Every `StartScan` gets the same task, which never fails. `Icons` is `IconIndex.Empty` until it is done (`IsReady`), so show letters meanwhile.
- `IconIndex.Resolve(named)` matches on the file name, whatever path the table gives. Of several files with that name, the one whose folder the table names wins. `IconIndex.Build(paths)` indexes paths of your own.

#### UI size setting

`ModUiSize.Bind(Config, "FarmHub")` binds your Interface > UiScale setting (0 to 200, default 0) with the standard description, applies it live and calls `ModUiSize.Set` for you. The description names the mod by splitting the name ("Farm Hub"). Pass `displayName` when that reads wrong, or a whole `description` (English, `\n`, Chinese) when your panels are not windows. Nothing is sent while the setting stays 0.

#### Share codes

0.21.0 and newer. `ShareCodec` turns any text into one short line a player can paste in a chat or a link, and reads it back. It is the format Mod Manager's `SLMM1-` profile codes use, so those keep working.

```csharp
using ExiledToolkit.Kit;

var code = ShareCodec.Pack("SLCD1-", text);   // "SLCD1-" and the text, compressed, in base64 with "-" and "_"
var (read, problem) = ShareCodec.Unpack(pasted, "SLCD1-", maxPastedLength: 200_000, maxUnpackedBytes: 1_000_000);
if (problem is ShareProblem.TooBig) Show(Words.TooBig);
```

- `Unpack` finds the first code with your prefix anywhere in the pasted text, so words around it are fine. Spaces and line breaks are taken out first, since chat apps break long lines. Because of that, words right after the code join it, even with a space between, and can break it. A full stop or a comma after the code stops that, and a code at the end of the message always reads.
- Pasted text longer than `maxPastedLength` is refused before anything is decoded. A code that unpacks to more than `maxUnpackedBytes` is refused as soon as it passes the limit, so a pasted code cannot fill the memory.
- `problem` is null when it read. Otherwise it is `Empty` (nothing pasted), `NotACode` (no code with your prefix), `Broken` (cut off or changed) or `TooBig`. The words the player sees are yours to write.
- The prefix must match exactly, upper case included. Put a version number in it (`SLCD1-`) so a later format can use a new one.
- What goes inside is up to you. If you write lines of tab-separated fields, `ShareCodec.EscapeField(value)` writes `%`, tabs and line breaks as `%25`, `%09`, `%0A` and `%0D` so no field can split a line, and `UnescapeField` undoes it. Count your lines in a last line, as Mod Manager does, if a code cut short in a chat must be refused rather than read in part.

#### Other players

0.22.0 and newer. `OtherPlayers` says whether other people play in this game, for a mod that pauses the game or changes its speed on its own. Multiplayer reports to it every frame while a game is shared. With no report, every value is the one for a game played alone.

```csharp
using ExiledToolkit.Game;

if (OtherPlayers.IsGuest) return;                  // this copy joined someone else's game; the host sets time and speed
var isBusy = IsMyCharacterBusy() || OtherPlayers.IsAnyBusy;
if (OtherPlayers.Count > 0) { /* someone else plays here: don't pause because this window lost focus */ }
```

- `Count` is how many other people play in this game, 0 when alone. A guest always counts the host.
- `IsAnyBusy` is true when another player has an order waiting or running.
- `Report(count, isGuest, isAnyBusy)` and `Clear()` are for the multiplayer mod. Nothing else should call them.

In a shared game the world runs only on the host. A friend's copy shows a copy of the host's world. So a mod that changes the world (moves items, gives items, changes a machine) does it on the host, for the friend's character, and sends what it shows to that friend. 0.23.0 and newer adds what that takes. With no multiplayer mod, every call acts as if this copy plays alone: sends return `false`, `ActingFor` is `null`, `RunFor` just runs, and ids stay the same.

```csharp
using ExiledToolkit.Game;

const string Channel = "com.me.mymod.sort";

// Both copies listen. Listeners run on the main thread.
var listening = OtherPlayers.Listen(Channel, message =>
{
    if (!OtherPlayers.IsHost) return;

    var chest = BitConverter.ToInt64(message.Body, 0);
    OtherPlayers.RunFor(message.From, () => SortChest(chest));
});

// The button: a guest asks the host to do it, by the host's id for the chest.
if (!OtherPlayers.IsGuest) SortChest(chestId);
else if (OtherPlayers.HostIdOf(chestId) is { } hostChest) OtherPlayers.SendToHost(Channel, BitConverter.GetBytes(hostChest));

listening.Dispose(); // stop listening
```

- `IsHost` is true when other people play here and this copy is not a guest.
- `ActingFor` is, on the host, the character of the friend the game is acting for right now: their action, their character's update, a call from their screen, or `RunFor`. It is `null` for the host's own player, on a guest and when alone. Read it on the main thread.
- `Listen(channel, heard)` calls `heard` with a `PlayerMessage(Channel, From, Body)` for every message on that channel, at the next frame, on the main thread. Use your plugin GUID, a dot and a word as the channel. Dispose what it returns to stop.
- `SendToHost(channel, body)` sends from a guest. `SendTo(character, channel, body)` and `SendToEveryone(channel, body)` send from the host. On the host `From` is the sender's character; on a guest it is 0, the host. Messages on one channel arrive in order and none is dropped while the players stay connected. A guest can only send once it is playing: `IsGuest` is already true while it asks to join, gets the save and loads, and `SendToHost` returns false all that time, so try again later. The host can send to a player once `Joined` has fired for them. A body can be up to 64 KB (`OtherPlayers.MaxBodyBytes`); a bigger one is refused.
- `RunFor(character, run)` runs `run` on the host as that friend: their character in the player's seat, and what the game shows going to their screen. For the host's own character, on a guest and when alone it just runs. It returns `false` when the character isn't known.
- `HostIdOf(id)` and `LocalIdOf(hostId)` turn ids of agents (characters, furniture, robots) and items between a guest's copy and the host. On the host and alone they return the same id. They return `null` for an id that isn't known. Multiplayer knows characters, furniture, robots, zombies and items on the ground. Items in a bag or in storage get new ids on a guest's copy and aren't paired, so those return `null`. The items a guest's screens list already have the host's ids.
- `Joined` and `Left` fire on the host, on the main thread, with the friend's character. Use `Joined` to send a new friend what your mod keeps.
- Toasts follow on their own: `Toasts.Show` on the host while `ActingFor` is a friend shows the toast on that friend's screen only, and returns `ToastId.None`. When they click it, `OnClick` runs on the host, as them.
- `Connect(link)`, `Disconnect(link)`, `Deliver`, `ReportJoined` and `ReportLeft` are for the multiplayer mod, which implements `IPlayerLink`. Nothing else should call them.

#### Holding a speed

0.22.0 and newer. `TimeScale.Hold(time, scale)` makes the game run at `scale`, for a speed the speed buttons don't have. It sets the speed the same way the game's speed buttons do, so the clock, the page's timers and the progress bars all follow it. Pressing a speed button sets the speed back to that button's. It doesn't cancel the game's temporary speed changes: the temporary speed-up, the idle slowdown and the hold boost. When one of those ends, the game can put its old speed back over yours, so check for them and hold again if you need to.

```csharp
using ExiledToolkit.Game;

if (GameSingleton.Existing<BattleLogicWorld>()?._GameTimeManager is { } time) TimeScale.Hold(time, 1.5f);
```

#### Translations

Toolkit 0.33.0 and newer. A player with a community translation pack sees your text in their language when a translation file has it. Translations find a line by its English, so you get them for free as long as every line goes through a `Phrase`.

```csharp
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using ExiledToolkit.Web;

// Core/Texts.cs: every line the mod shows, in one place.
internal static class Texts
{
    public static readonly Phrase Saved = new("Saved {0}", "已保存{0}");
    public static readonly Counted Traps = new(new("{0} trap", "{0}个陷阱"), new("{0} traps", "{0}个陷阱"));
}

toast.Show(Texts.Saved.Say(GameLanguage.IsChinese(), name));

// Item names and descriptions the mod adds to the game's text tables.
var text = GameText.Of(config);
text?.Write("Item_MyMod_Name", Texts.ItemName);
if (text?.Pointers != _written) { /* the game made new tables: write them all again */ }

// A page script that keeps only its English.
var words = new PageWords("window.__slfarmhub.words", PageTexts.All, PageTexts.Counts);
var page = new WebPage(...) { Words = words.Script, ToolkitScripts = new[] { WebPage.Text } };
```

- Keep every line in `Texts` classes, static classes whose names end in `Texts`, with a `Phrase` or `Counted` per line. Fields, nested classes, lists and dictionaries of them all count. `WriteTranslationFiles` finds them there, by name, in every mod that references the Toolkit.
- Write a whole sentence as one phrase with `{0}` slots. Never build a sentence out of pieces, since other languages put the pieces in another order. When a slot holds another line (an item name in "Unpack {0}"), pass the phrase itself: `Say` picks it too, and `Unpack.With(name)` gives a `FilledPhrase` whose `En`, `Zh` and `Pick` fill each language on its own.
- Pick for the player with `Pick(isChinese)` and `Say(...)`. For the English or the Chinese whatever the player uses (a log line, a fixed table), read `.En` or `.Zh`.
- `TextsCheck.Problems(typeof(Texts))` lists what is wrong: a half left empty, Chinese missing from the Chinese, the halves filling in different slots or tags, one English with two meanings. Add a test that asserts it is empty. `TextsCheck.cs` has no game types, so your test project can compile it in like `Phrase.cs`. From 0.41.0 the reward editor's `{0|hour}` counts as `{0}`.
- `GameText.Of(config)` gives the game's text tables, or null before they load. `Write(key, phrase)` puts a line in the English and Chinese tables and in the one for the translation pack in use. The game builds that last one again when the player picks another pack, so keep `Pointers` and write again when it changes. Writing only to the English and Chinese tables leaves pack players looking at raw keys. `Write(key, filled)` takes a `FilledPhrase` too, and the pack's table gets each part translated. To add a sentence to a line the game already has (a quest text), use `Change(key, phrase, (line, part) => ...)`: it hands you each table's line and the phrase in that table's language.
- `PageWords(target, phrases, counts)` sends a page the words for the game's language, an object from each English line to the line to show. Set its `Script` as `WebPage.Words` and add `WebPage.Text` to `ToolkitScripts`. On the page, `ExiledText.tr(words, "Saved {0}", name)` shows a line and `ExiledText.count(words, "{0} trap", "{0} traps", n)` a count. A count has a comma between thousands (4,433), on a page and in `Counted.Say`, from 0.36.1. For an amount that can have a decimal (1.5 days), use `SayAmount(isChinese, amount, decimals, ...)` from 0.39.0. It rounds to that many places, and a decimal takes the many line or the form the translation's language uses for it. On a page, round the number yourself and pass it to `count` or `countNamed`, which pick the same form from 0.39.0. A line the page lacks shows in English. The words go again when the language or the translation changes.
- A page that reads its words by names of its own (`words.title`) passes `PageWords(target, named)`, a list of `(name, phrase)` pairs, from 0.34.0. Every line is sent under its name. For counts, pass `PageWords(target, named, counts)` with `(name, counted)` pairs, from 0.37.0, and show one with `ExiledText.countNamed(words, "saves", n)`. To style the number yourself, `ExiledText.countNamedLine(words, "saves", n)` (0.38.0) gives the right line for that count with {0} still in it, and `ExiledText.number(n)` writes the number the same way the count functions do.
- A page with its own English and Chinese switch, such as a Mod Manager tab, sends `ScriptForBoth()` with its data, from 0.35.0. The page gets `{ en: {...}, zh: {...} }` and shows a line with `ExiledText.tr(words[lang], "Saved {0}", name)`. With a translation in use, both sides hold the translation.
- A mod that sends its own calls in place of `WebPage.Call` keeps a `WordsDue` for each page, from 0.36.0. `Take(isChinese)` gives the words when the page needs them and an empty string otherwise; put it in the call ahead of whatever shows them. Call `Forget()` when the script is sent again or a call did not leave.
- Join lists and sentences with `JoinTexts` (0.34.0 and newer), never with a comma or space of your own: `List(isChinese, items)` gives "Rope, Nails" and "绳子、钉子", `ListWithAnd` "Rope, Nails and Glue", `Semicolons` "a; b", `Sentences` puts sentences one after the other (a space in English, nothing in Chinese) and `Label(isChinese, "Stove", name)` gives "Stove: ..." and "...：...". A translation can change each one. `JoinTexts.cs` has no game types, so your tests can compile it in.
- Ship translations inside your own DLL, from 0.47.0. Put them in `translations/<code>.json` in your project, in the same format as a player's file, and embed them with the line below. The name has to start with your assembly's name. Everyone who has your mod and Toolkit 0.47.0 gets them. A player's own file wins over yours.
- Give your file every line your mod shows, also one another mod shows with the same English. Lines are looked up by their English, for all mods together, so when two mods translate the same English in different ways, only one of them shows, everywhere.
- `TranslationCheck.Problems(typeof(Texts).Assembly, "MyMod", typeof(Texts))` (0.47.0) lists the lines with no translation, the translations whose English changed, and anything the Toolkit would leave out. Add a test that asserts it is empty. Embed the same files in your test project under the same names, and compile in `Phrase.cs`, `TextsCheck.cs`, `TranslationFile.cs` and `TranslationCheck.cs`, which have no game types.
- The `Language` setting lists the languages the Toolkit itself comes in and those in the player's own files. A language only your mod has still shows when the player's language pack is in it.

```xml
<EmbeddedResource Include="translations\*.json" LogicalName="MyMod.translations.%(Filename)%(Extension)" />
```

- `Bilingual.Split(text)` splits text written as English lines then Chinese lines, the way config descriptions are written, into a `Phrase`. Mod Manager splits them the same way.
- `GameLanguage.Code()` is `"en"`, `"zh"` or the pack's code. `Translation.Version` goes up whenever the language or the translation changes: key anything you cache from picked text on it.
- Config descriptions stay English, then `\n`, then Chinese. Mod Manager shows the translation of the English when there is one.

#### Small helpers

All in `ExiledToolkit.Kit`:

- `Phrase(En, Zh)`: `Pick(isChinese)`, `Say(isChinese, args)` (numbers written the same in every culture), `Phrase.FromGame(line)`. `Counted(One, Many).Say(isChinese, count, more)` picks One only for 1, with the count as `{0}`. From 0.33.0 both show the player's translation when there is one; see [Translations](#translations).
- `SlicedJob(steps)`: a long job as an `IEnumerable<bool>`. `Advance(isSliceSpent)` runs steps until a step yields false, the slice is spent or the job ends, at least one step per call, and returns `IsDone`.
- `Clock.Now`: seconds as a `double`, any thread, without the boxing Unity's clocks cost.
- `ReplySlot`: `Open()` numbers a call to the page, `Offer(call, reply)` (any thread) keeps only the answer to the newest call, `Take()` hands it over once.

### Upgradable furniture

Toolkit 0.48.0 and newer. `FurnitureUpgrades` (in `ExiledToolkit.Upgrades`) gives a furniture upgrades the player pays for with materials. You describe the upgrades, and the Toolkit does the button, the screen, the paying, the saving and the loading.

```csharp
using ExiledToolkit.Kit;
using ExiledToolkit.Upgrades;

FurnitureUpgrades.Register(new UpgradeSet
{
    Guid = Plugin.Guid,
    Id = "MyMod.Bench",
    Title = new Phrase("Big Bench", "大工作台"),
    FirstFurnitureId = 990100,
    StockFurnitureId = 60009,
    Tracks = new[]
    {
        new UpgradeTrack("lamp", new Phrase("Lamp", "灯"), LampSvg, new[]
        {
            new UpgradeStep(new Phrase("Desk lamp", "台灯"), new Phrase("Lets you work at night.", "夜里也能工作。"))
            {
                Materials = new[] { new ItemCount(20372, 2) },
            },
        }),
    },
    Stats = levels => MyStats(levels),
    WriteRows = levels => WriteMyRow(levels.FurnitureId, levels["lamp"]),
    Changed = (instanceId, before, after) => RedrawMyBench(instanceId, after),
});
```

- **Every mix of upgrades is a furniture row of its own.** The rows start at `FirstFurnitureId`, and there are `Combinations` of them, so keep all those ids free. `WriteRows` writes one row when a piece first needs it, and the game then reads its power, stats and anything else from that row. A furniture that grows plants gets plant rows the same way, from `FirstPlantId`.
- **Furniture that already has a row** (0.53.0 and newer): set `BaseFurnitureId` to that row to upgrade a furniture from the game, or one your mod already saves its own way. `FirstFurnitureId` still says where the upgraded rows start, and the row at that id itself stays unused. A piece without upgrades keeps its row and is never touched in a save. `WriteRows` can be called for that row too, so just return true when you have nothing to write there.
- **Write the rows again** for everything in `RowsInUse(setId)` when the game loads its tables afresh, and when a setting changes your numbers. The base row is always in that list.
- **The button**: call `FurnitureUpgrades.WriteButton(config)` each time you write your rows. When it returns true, add `FurnitureUpgrades.ButtonId` to the row's `FurnitureFunc` list.
- **Never change** the set's `Id`, a track's `Id` or the order of a track's steps after a release, since saves hold them. Add new steps at the end of a track.
- **Settings**: call `Register` again with the new materials or levels. It replaces the old set, and an open screen shows the change.
- **Costs the player can change** (0.49.0 and newer): list the upgrades as `UpgradeOption`s and make an `UpgradeCostSettings` when your mod loads. It adds a materials and a level setting for each one. Pass its `Entries` to `LiveSettings.Watch` and `Read()` them into a new `UpgradeCosts`, whose `Steps(trackId)` go in your tracks. A list that can't be used falls back to the default, and `Problems` holds the reason for your log. Answer Mod Manager's `Problem` question with `UpgradeCostSettings.Problem(section, key)`. If your mod comes with translations, translate the two descriptions too. `UpgradeCostNotes` returns them for a test.
- **What a piece gives back** (0.49.0 and newer): add `UpgradeCosts.GivenBack(levels, percent)` to the row's `RemoveGet`. `ItemList` reads, writes and shares out item lists for your other settings.
- **The model** (0.49.0 and newer): `UpgradeModel` shows and hides the parts of each placed piece. See [Models that change with upgrades](#models-that-change-with-upgrades).
- **Saves**: a piece is saved as `StockFurnitureId` with a mark that holds its upgrades, so a save still loads without your mod. Return true from `SavesAsStock` while your uninstall setting is on, and pieces are saved as plain game furniture.
- **Multiplayer**: only the host can open the screen and buy. `Changed` runs on every player's game.
- **The picture** is optional. Give `UpgradePicture` its parts, each with an image and a depth image of the same size, and `Shown` the names of the parts for a mix of upgrades. In a depth image, red * 256 + green is how far away the pixel is.
- To give a placed piece upgrades for free, such as from a test button, call `FurnitureUpgrades.Give(instanceId, levels)`. Get the levels from `set.With(...)`. It returns false in a friend's game.
- To give every placed piece all its upgrades, call `FurnitureUpgrades.GiveAll(setId)` (0.49.0 and newer).
- **Crafting what's missing** (0.52.0 and newer): if your mod can craft items, set `FurnitureUpgrades.Crafter` to your own `IUpgradeCrafter`. The screen then gets a button that hands you the upgrade the player is short of materials for. `UpgradeOrder.StillNeeds()` lists what the step costs, and returns null once it was bought or the piece is gone. Crafting Hub uses this to fill its workbench queue.
- Every upgrade changes the piece's furniture row. If your mod remembers furniture by row id, remember `FurnitureUpgrades.BaseId(id)`.
- Everything here is for the game's main thread.

#### Models that change with upgrades

Toolkit 0.49.0 and newer. Build one prefab with every part an upgrade can add, and put your own model under one object with a name no other furniture uses. `UpgradeModel` then takes care of the placed pieces.

```csharp
private static readonly UpgradeModel Placed = new("MyMod.Bench", "MyBench")
{
    Switched = new[] { "Lamp", "Drawer" },
    IsShown = (part, levels) => part == "Lamp" ? levels["lamp"] > 0 : levels["drawer"] > 0,
    SizeOf = levels => levels["lamp"] > 0 ? "tall" : "low",
    InView = "Top",
    Create = (piece, body) => new PlacedBench(piece, body),
    Failed = ex => Log.LogError($"the bench's model stopped following its upgrades: {ex}"),
};
```

1. When your mod loads, call `Placed.Apply(hooks, "a bench may not show its upgrades")`.
2. While you build the prefab, call `AddGlow` for each material that should go dark without power.
3. When the prefab is finished, call `Measure` with one mix of upgrades for each size and the box around the piece. The collider and the head bar then fit every size.
4. Call `Placed.Refresh(instanceId, after)` from the set's `Changed`.
5. Call `Placed.Animate()` every frame.

For power and moving parts, make a class from `PlacedUpgrade`. `HasPower` says whether the piece runs. `Move(seconds)` runs every frame while it has power and is in view, and `Stop()` while it has none. `Check` runs each time the game puts the piece up. `Part(name)` finds any object on it. A furniture without power or moving parts needs no class, and can leave out `Create`.

### Colors and light patterns

Toolkit 0.55.0 and newer, in `ExiledToolkit.Lights`. `FurnitureColors` gives your furniture a Colors button that opens a color picker. The player picks a color for each part you name, up to six light colors, a pattern (Steady, Twinkle, Fade, Chase or Flow), the speed, the brightness, and whether the lamp lights the room. You draw the result and save it.

```csharp
var plain = new LightLook(
    new[] { KeyValuePair.Create("cord", Rgb.Parse("1f3a24")!.Value) },
    new[] { Rgb.Parse("ffcc88")!.Value });
var kind = new FurnitureColorKind(new Phrase("Fairy lights", "串灯"), new[] { new ColorPart("cord", new Phrase("Cord", "电线")) }, plain);

FurnitureColors.Register(new FurnitureColorSet(
    Guid: "com.you.lamps",
    KindOf: row => row == MyLampRow ? kind : null,
    LookOf: instanceId => looks.TryGetValue(instanceId, out var look) ? look : null,
    Changed: (instanceId, look) => { looks[instanceId] = look; Repaint(instanceId); }));
```

- **The button**: call `FurnitureColors.WriteButton(config)` each time you write your rows. When it returns true, add `FurnitureColors.ButtonId` to the `FurnitureFunc` list of your furniture rows.
- `Changed` runs many times while the player drags, so keep it cheap. It also runs when a friend changes a piece in a shared game. The Toolkit sends the changes, and the host sends every look to a player who joins.
- **Saving**: `look.Text` is one line of small letters, digits, dots and hyphens. `LightLook.Parse(text)` reads it back, or gives null when the text is damaged. Call `look.On(plain)` after reading, so a part you added later gets its default color.
- **Drawing**: for each bulb, `LightMotion.Color(look, spread, bulb, time)` gives its color and `LightMotion.Level(...)` how bright it is. `LightMotion.IsMoving(look)` is false when you only need to draw it once.
- Set `HasLights = false` on the kind for furniture that only has part colors.
- For anything that isn't placed furniture, open the picker yourself with `ColorPicker.Open(new ColorRequest(title, parts, look, plain, changed))`. It returns false when the picker can't show right now.

### Furniture models built while loading

Toolkit 0.50.0 and newer. A mod that builds its own furniture model the first time the game asks for it makes the game stand still while it builds. `ModelBuilds` (in `ExiledToolkit.Game`) builds them while a map loads instead, behind the loading screen.

```csharp
using ExiledToolkit.Game;

// When your mod loads, once for each model:
foreach (var look in Looks) look.Build = ModelBuilds.Add("My Mod", look.Name, () => Template(look));

// In your hook on BattleResource.LoadOfficialPrefab:
__result = look.Build.Get() ?? BattleResource.LoadPrefabWithFallback(look.StockPath);
```

- **The build function** builds the template and returns it, or returns the one it built before. Return null when it can't be built. It runs after the game has loaded the map's furniture, so `LoadPrefabWithFallback` can give it the stock prefab it copies.
- **Each model is built once** per launch, in the order you added them. If the game destroys a template, it is built again at the next load.
- **A model that fails** (the function throws or returns null) is logged and not tried again until the game restarts. The others and the load carry on. `Get()` then returns null, so give the game the stock prefab.
- **The log** has a line for each model with how long it took, and a total for each load. If `Get()` has to build a model outside loading, its line says so, with the time the game stood still.
- Everything here is for the game's main thread.

### Christmas looks

Toolkit 0.55.0 and newer. `ChristmasLooks` (in `ExiledToolkit.Game`) gives furniture with its own model a Christmas look. It works like the game's looks: the player needs the free Christmas DLC, claims its furniture bundle once per save, and picks the look in the Renovation tab of Planning Mode.

```csharp
using ExiledToolkit.Game;

// When your mod loads, once for each model:
ChristmasLooks.Add("My Mod", "Log Sofa", furnitureId, "Mod_LogSofa", () => Resource("LogSofa_Xmas.glb"));
```

- `"Mod_LogSofa"` is the `ResName` on your furniture row. Your hook on `BattleResource.LoadOfficialPrefab` gives the normal model for it, and the look is made from that. Rows that share a `ResName` need one call.
- **The file** is a `.glb` with one node for each part of your model, placed at the part's pivot. Its `extras` say which of your meshes to take off (`replaces`) and which to repaint (`repaints`), each with the mesh's name and number of triangles. Meshes are named `Body_0`, `Body_1` or `Body_mesh0`, `Body_mesh1`.
- Lights, colliders, moving parts and everything else on your model stay as they are.
- The meshes it adds have `_xmas` in their names (`Body_xmas0`). Skip them if your mod sets the glow or color of every mesh on a placed piece, or the Christmas lights change with it.
- **It is built** while a map loads if a piece on the map wears it, and otherwise the first time the player picks it. If that fails, the piece keeps its normal model and the log says why.
- Call `ChristmasLooks.Refresh()` when you change the `ResName` on a row while the game runs.

### Your own sounds

Toolkit 0.56.0 and newer. `GameSound` (in `ExiledToolkit.Game`) plays sound your mod makes in code. It goes through the game's sound system, so it follows the player's volume slider.

```csharp
using ExiledToolkit.Game;

var sound = new GameSound(GameSoundBus.Effects, Fill, message => Log.LogError(message));

sound.Play();     // then sound.Update() once a frame, and sound.Stop() when there is nothing left to play

static void Fill(Span<float> samples) { /* left and right by turns, 48,000 of each a second, from -1 to 1 */ }
```

- **The fill runs on the game's sound thread.** Don't touch the game in it, and write the whole buffer every time.
- `GameSoundBus.Music` follows the music slider instead.
- If the sound can't start, the log gets one line and `HasFailed` is true.

### Mods menu

`ModsMenu` puts an entry in the inventory toolbar's "Mods" dropdown, between the game's discard and sort buttons. Every mod's entries share the one button, and the button only shows while at least one entry wants to be listed. The same button also sits in the bag panel of the workbench, stove, ration press, greenhouse, drone hub, brewing barrel, dye vat, rat cage, material rack and shop screens (not the shredder or the drone trade), but it lists only the entries that set `Stations = true`. The rest stay on the inventory.

```csharp
using ExiledToolkit;

ModsMenu.Add(new ModsMenuEntry("mymod.sortall", "Sort all", SortAll)
{
    ChineseLabel = "全部整理",
    Title = "Sort every item in your bag",
    ChineseTitle = "整理背包里的所有物品",
    Icon = "M4 6h16v2H4zM4 11h12v2H4zM4 16h8v2H4z",
    Order = 300,
    Hotkey = "F7",
    Stations = true,
    IsShown = () => IsBeforeDisaster(),
});
```

- The id is unique across mods: 1 to 64 letters, digits, `.`, `_` or `-`. Adding an entry with an id already in use replaces it, and `ModsMenu.Remove(id)` takes it out.
- The label and tooltip show in the game's language, and empty Chinese text shows the English. `Icon` is the `d` of an SVG path on a 24-unit grid.
- Rows sort by `Order`, then id. Storage Hub uses the 100s and Unpack All 200.
- `IsShown` is asked on the main thread a few times a second. Leave it out to always list the entry. One that throws counts as hidden and is logged once. The dropdown itself shows only on the inventory's item tab and the station screens.
- `Hotkey` is shown at the right of the row as given. Leave it empty for none. To change it, add the entry again with the same id.
- `Stations = true` also lists the entry on the station screens' bag panel (since 0.15.0).
- The click action runs on the main thread after the menu has closed. One that throws is logged to `BepInEx\exiled-toolkit.log`.
- While the menu is open the game's hotkeys are held back, and Esc closes the menu.

### Pause menu and title screen

`GameMenu` puts a button in the game's pause (Esc) menu or on its title screen, drawn like the game's. The Toolkit keeps it there when the game redraws the menu and shrinks the menu's buttons, gaps and text to fit the screen however many buttons mods add (down to half size, and past that the list scrolls).

```csharp
using ExiledToolkit;

GameMenu.Add(new GameMenuButton("mymod.backup", "Back up now", GameMenuPlace.PauseBottom, BackUpNow)
{
    ChineseLabel = "立即备份",
    Order = 200,
    Accent = "#8fc7bf",
    IsShown = () => IsInRun(),
});
```

- `PauseTop` goes right after the game's Settings, `PauseBottom` at the bottom just above Restart (when the game shows it) and Save & Exit, and `Title` right before the title screen's Exit.
- The id is unique across mods: 1 to 64 letters, digits, `.`, `_` or `-`. Adding a button with an id already in use replaces it, and `GameMenu.Remove(id)` takes it out.
- The label shows in the game's language, and empty Chinese text shows the English.
- Buttons in one place sort by `Order`, then id. Mod Manager uses 100 on the title screen and at the top, Save Backups 200 and 210 at the bottom, and New Loop Plus 900, so its button sits last above Save & Exit.
- `Accent` colours the button's left edge (the bar, on the title screen) as `#rgb` or `#rrggbb`. Leave it empty for the game's.
- `IsShown` is asked on the main thread a few times a second. Leave it out to always show the button. One that throws counts as hidden and is logged once.
- The click action runs on the main thread, with the menu still open. On the title screen it runs after the game's click animation. One that throws is logged to `BepInEx\exiled-toolkit.log`.
- Never add your own nodes to these two menus: they would not count when the Toolkit fits the menu.

### HUD buttons

A mod that adds a button to the HUD's tool column (`.vertical-tools` in CoreUI1 or CoreUI0) marks it with `data-etk-dock="<order>"`. Past four shown buttons the Toolkit lays the column out four high: the last four stay in the first column, and the rest fill columns to the right, top to bottom. Marked buttons come first, lowest order first, then the game's buttons and unmarked ones in page order. Trap Hub uses 10, Package Bank 20, Farm Hub 30 and Defense Manager 40.

Nothing else is needed, and the mark does nothing without the Toolkit, so a mod can keep the Toolkit optional.

The player's `HudButtonSize` zooms the whole column, the game's buttons with the mods', so a button needs nothing more to follow it.

The player's `HudButtonStyle` restyles every `.ui-btn` in the column, so a button that uses the game's `ui-btn icon-sq` classes takes the style with nothing more. The Toolkit marks the buttons it has an icon for with `data-etk-ic="<tool>"`, hides their `svg.icon-svg` and adds its own `svg.etk-ic` beside it. It knows the buttons by their classes (`th-hud-btn`, `pb-hud-btn`, `fg-hud-btn`, `fh-hud-btn`, `dm-hud-btn`, `mso-hud-btn`, `pm-hud-btn`, `sh-hud-btn`). Any other button keeps its own svg, filled with the style's amber, so keep its fill at `currentColor`. Badges named `th-hud-badge`, `fh-hud-badge`, `mso-hud-needs` and `mso-hud-working` take the stamped look of the extras.

To draw anything else in the player's style, read the HUD page's `<html>`: `data-etk-look` is `classic`, `lamplight`, `fieldkit` or `signal`, and `data-etk-tips` is `paper` when tips wear Field kit's paper tags, `dark` otherwise. In every style but Classic the page also has these colour variables: `--etk-accent` (and `--etk-accent-rgb` as `r,g,b`), `--etk-panel`, `--etk-edge`, `--etk-text`, `--etk-muted`, `--etk-track` (an empty bar), `--etk-radius`, and `--etk-tip-bg`, `--etk-tip-edge`, `--etk-tip-text`, `--etk-tip-muted` for tips. Always give a fallback, `var(--etk-panel, #111)`, for Classic and for players without the Toolkit.

### Phone apps

A mod that adds an app to the phone's home screen (PhoneSMS.html) builds it like the game's (`.app` with `.app-icon` and `.app-label`), puts it in `.app-grid`, and marks it with `data-etk-phone="<order>"`. The Toolkit moves marked apps into `.app-dock` after the game's apps, lowest order first, and past four shown apps lays the dock out in rows of four. Without the Toolkit the app stays in `.app-grid`. Look the app up by its class anywhere in the document, not only in `.app-grid`, or it is added again once moved. Field Guide uses 10 and Neighbor Basket 20.

### UI size

The player's `UiScale` setting draws mod windows bigger or smaller with CSS `zoom`. A page script hands each window or panel it draws to `ExiledUi.size` once, right after it puts the element in the page, and the Toolkit zooms it at once and again after every change of the setting. Carry this helper in the script and call it instead: it holds panels until the Toolkit's script has loaded, so load order does not matter, and it does nothing without the Toolkit, so the Toolkit can stay optional.

```js
function uiSize(el, options) {
  var ui = window.ExiledUi;
  if (ui) {
    ui.size(el, options);
    return;
  }
  var waiting = window.__exiledUiWait = window.__exiledUiWait || [];
  waiting.push([el, options]);
  if (waiting.length > 32) waiting.shift();
}

uiSize(root);                                         // a window
uiSize(backdrop, { fit: backdrop.firstChild });       // a full-screen backdrop: the window inside it must fit
uiSize(tooltip, { fit: false });                      // never shrunk to fit
uiSize(root, { onZoom: function (zoom) { refit(); } });
uiSize(column, { fit: page, pageFits: true, onZoom: function () { applyViewportFit(); } });   // inside a page that fits itself
uiSize(screen, { fit: screen.querySelector('.layout'), fitWidth: true });   // a screen that fills the window and needs its width
```

- Above 100%, a panel whose box would run past its page's window is zoomed as far as still fits, and never below 100%. `fit` names the element whose box is measured. Leave it out to measure the panel itself.
- `onZoom(zoom)` runs after each new zoom, say to place the panel again. One that throws is skipped and does not stop other panels.
- `pageFits: true` is for a panel added inside a game page that zooms its own body down when its panels are too big for the window (the workbench and several machine screens do). `fit` is then measured at the page's own size, without that body zoom, so the panel grows only as far as the whole page still shows at full size and the game's panels keep their size. Have `onZoom` ask the page to fit itself again.
- `fitWidth: true` is for a screen that fills its window and is laid out for a width it needs, say three columns side by side (Toolkit 0.32.0 and newer). When `fit` is wider than the window, the screen is drawn smaller than 100% until it fits, down to half size, the way the game draws its pages on a small screen. Its height never takes it below 100%, since a screen that tall can scroll. An older Toolkit ignores the option.
- In a zoomed panel, `getBoundingClientRect` and mouse positions are screen pixels, while `left`, `top`, `width` and `offsetLeft` inside it are the panel's own pixels. Divide screen pixels by `el.currentCSSZoom` before writing them as positions.
- A panel taken out of its page, or left in a page that reloaded, is let go. Hand it over again when you put it back. Handing the same element twice changes nothing but its options.
- `ExiledUi.scale` is the size now as a factor (1.25 at 125%).
- A mod with a UI size setting of its own passes its name as `mod` with every panel (`uiSize(root, { mod: 'FarmHub' })`) and, when the setting loads or changes, calls `ExiledToolkit.ModUiSize.Set("FarmHub", percent)` from C# (Toolkit 0.11.0 and newer). 75 to 200 draws that mod's panels at that size whatever `UiScale` is, and 0 has them follow `UiScale` again. The name is letters, digits, dots, dashes and underscores. With an older Toolkit the call throws `MissingMethodException`, so keep it behind the same guard as the rest of the optional Toolkit calls. `ExiledUi.scaleOf(name)` is the size that mod's panels are drawn at now.
- `ExiledUi.zoomAt(el)` is the zoom the Toolkit draws `el` at through the panels it sits in, and 1 outside any. The page's own zoom is not counted. A tooltip drawn on the page's body for a row inside a panel can take this zoom to match the panel. Read it again on each draw, since the size can change while the tooltip shows.

### Typing

While any text box in any page has the keyboard, the Toolkit stops the game's hotkeys and the camera keys by itself, so a mod's search box needs nothing for that. A mod that reads its own hotkeys with `Input.GetKeyDown` skips them while `ExiledToolkit.Typing.IsActive` is true (Toolkit 0.12.0 and newer). Read it on the game's main thread. With an older Toolkit the read throws `MissingMethodException`, so keep it behind the same guard as the rest of the optional Toolkit calls:

```csharp
[MethodImpl(MethodImplOptions.NoInlining)]
private static bool IsTypingUnguarded() => ExiledToolkit.Typing.IsActive;

if (Input.GetKeyDown(Key) && !(IsToolkitLoaded && IsTypingUnguarded())) Toggle();
```

- A box counts while it has focus: a textarea, a contenteditable element, or an input of type text, search, number, email, password, url or tel that is not disabled or read-only. Checkboxes, sliders and buttons do not count.
- A box that is removed or hidden stops counting within a quarter of a second. A click on the world (not on any UI) takes the keyboard from the box.
- The game's text boxes count too, such as the item search and a storage's name, since they sit in the same pages. A mod needs no hook of its own on `HotKeyManager.Update` to skip its keys there.

### The shared look

Toolkit 0.51.0 and newer. My mods' windows share one look: flat dark panels, item tiles, yellow main buttons. A page script gets it with `ToolkitScripts = new[] { WebPage.Text, WebPage.Look }`, and then draws with `window.ExiledLook`.

```js
var L = window.ExiledLook;

L.dress(document);                                    // the styles, once per document
var win = L.el(document, 'div', 'ex-ui ex-win');      // an element with a class, and text if you pass it
L.list(box, rats, function (rat) { return rat.id; }, makeRow, updateRow);
```

- `list(parent, items, key, make, update)` keeps one element per item. A redraw makes only the new ones, removes the ones that are gone, and calls `update(node, item, index)` on each. Leave everything else out of `parent`.
- `text`, `cls`, `show`, `off`, `attr`, `img` and `bar` set one thing on an element, and only when the value is new. Once you set something with them, always use them for it, since they remember what they wrote last.
- `grow(scroller, onMore)` is for long lists. It calls `onMore` when the end comes near. Call `again()` on what it returns after you add rows, and `stop()` when the list goes away.
- Put `ex-ui` on your outermost element. The main classes are `ex-win`, `ex-head`, `ex-cols`, `ex-side`, `ex-main`, `ex-det` and `ex-foot` for the window, `ex-cat`, `ex-chip` and `ex-tab` for choosing what to see, `ex-card`, `ex-row` and `ex-ic` (an item tile) for lists, and `ex-go`, `ex-btn`, `ex-in` and `ex-sw` for buttons, text boxes and switches. `good`, `warn` and `bad` colour a tile, a pill or a bar. The rest are in `look.js`.

### Page API

A page script run in the game's root document (where `vuplex` and every page's iframe are) can use the Toolkit's helpers on `window.ExiledToolkit` instead of carrying its own copies (Toolkit 0.19.0 and newer). The game can run your script before the Toolkit's, so start through the ready queue. The same line works whichever ran first:

```js
(window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(function (etk) {
  etk.send('fh|', 'ready');
});
```

- A function pushed before the Toolkit's script loads runs when it loads, in the order pushed. One pushed after it loads runs right away. Each gets the API as its argument. One that throws does not stop the others.
- `etk.version` is 1 in Toolkit 0.19.0 and newer.

`send(prefix, message)` posts `prefix + message` to your C# side through `window.vuplex`. It returns `false`, and never throws, while the bridge is not there.

`addStyle(doc, id, css)` puts a `<style id="...">` with that text in `doc` (head, or body when there is no head) and returns it. Called again with the same id it adds nothing, and writes the text only when it differs. The element is kept on the document, so a call with it still in place searches nothing. It returns `null` for a document with neither head nor body yet.

```js
etk.addStyle(document, 'fh-style', CSS);
etk.addStyle(hudDoc, 'fh-hud-style', HUD_CSS);
```

`size(el, options)` is `ExiledUi.size` (see UI size) whichever of the Toolkit's scripts the game ran first: a panel handed over before the UI size script starts waits for it. Use it instead of carrying the `uiSize` wrapper: `etk.size(root, { mod: 'FarmHub' })`.

`watchPages(pattern, fn, options)` hands each game page whose iframe address matches `pattern` to `fn(doc, frame)`: once for each document the frame loads, from one check every 250 ms that every mod shares. A page already shown when you start watching is handed over at once. The empty document a new iframe holds first is never handed over.

```js
var watch = etk.watchPages(/ToolTable\.html/, function (doc, frame) {
  var list = doc.querySelector('.recipe-list');
  if (!list) return false;   // not drawn yet: asked again at the next check
  patchList(doc, list);
});

watch.refresh();   // your own state changed: hand over every page shown now again
watch.stop();
```

- Return `false` to be asked again at the next check, say until the game has drawn what you look for. Anything else means done with that document until the frame loads another.
- `{ everyCheck: true }` hands the page over at every check, for a mod that keeps something in a page the game redraws. Keep `fn` cheap then: keep what you found on the document and check it is still `isConnected` before you search (see perf.md).
- A `fn` that throws is asked again at the next check and does not stop other mods' watchers.
- `pattern` is a RegExp tested against the page's address (`pageAddress` below). Leave off the `g` flag.

`pageAddress(frame, doc)` (Toolkit 0.50.2 and newer) is the address of the page in an iframe, for a script that looks through the iframes itself. Some mods load their own copy of the bag or trade screen under another file name. This gives you the game's file name for those two, so `/BackpackUI\.html/` still finds the bag screen. Without `doc` it reads the iframe's `src`. With `doc` it reads the address that document was loaded from, which is `about:blank` until the page loads.

`addHudButton(options)` puts a button in the HUD's tool column, drawn like the game's bag button (`ui-btn icon-sq`, an `svg.icon-svg`, the hover tip), marked with `data-etk-dock` so the dock places it. The Toolkit puts it back when the HUD page reloads or the game draws its column again, and a check that finds it in place searches nothing.

```js
var hud = etk.addHudButton({
  id: 'fh-hud-btn',
  order: 30,
  icon: SPROUT_PATH,
  title: 'Farm Hub',
  tip: say('tip'),
  key: 'F6',
  shown: false,
  onClick: function () { etk.send('fh|', 'toggle'); },
});

hud.update({ shown: isLive, key: key });
hud.update({ badge: count });
hud.remove();
```

| Option | What it does |
| --- | --- |
| `id` | The button's class, unique across mods. It is a class name. Adding a button with an id in use replaces it, and a button with that class an older copy of your script left in the page is taken out. Keep the class the dock knows (`th-hud-btn`, `fh-hud-btn`, ...) so the button keeps its styled icon. |
| `order` | Its `data-etk-dock` order (see HUD buttons). |
| `group` | Which group the button goes in when a mod draws the buttons in groups: `items`, `home`, `defense`, `people` or `screen`. Leave it out and the buttons the Toolkit already knows go where they belong, and any other goes in `screen`. |
| `icon` | The `d` of an svg path on a 24-unit grid. `evenOdd: true` fills it even-odd. |
| `title`, `tip` | The tip's title and text. |
| `key` | Shown as a keycap after the title. Leave it empty for none. |
| `badge` | A count drawn on the button's corner (`99+` past 99), or a short text. Use 0 or empty for none. It has the class `etk-hud-badge`, which the button styles' extras stamp, and `badgeClass` adds one of your own. |
| `shown` | `false` keeps the button out of the column, say outside a game. Default `true`. |
| `onClick(event)` | Runs on a click. The click is stopped there, so the game's handlers never see it. One that throws is skipped. |
| `onPlace(node, doc)` | Runs each time the button goes into a page, say to add something of your own to it. |
| `pages` | Which HUD pages get the button. Default `/CoreUI1\.html/`. `/CoreUI[01]\.html/` adds it before the disaster too, in CoreUI0's `tooltip-wrapper` with its tip beside it. That tip has no keycap, so name the key in `tip` there. |

- `update(fields)` takes any of `title`, `tip`, `key`, `badge`, `shown` and `onClick`, and writes them into every button shown, in place: only the parts that changed, never a new button.
- `remove()` takes the button out of every page for good.

`window.__exiledtoolkitdock.arrange(fn)` lets one mod lay the tool buttons out itself. `fn(column)` runs each time the buttons change. Return `true` if you placed them, or anything else to leave that page to the dock. `arrange(null)` gives the buttons back to the dock, `refresh()` asks for a new layout and `group(button)` names a button's group.

## Build

This is a BepInEx 6 IL2CPP plugin. It compiles against BepInEx and the game's IL2CPP interop assemblies, so a game install with BepInEx set up and started once is required. Those assemblies come from the game and are not part of this repo. The .NET 8 SDK is required.

```
dotnet build src/ExiledToolkit -c Release -p:GameDir="C:\path\to\Survival Log"
```

`GameDir` is the game folder. The default in the project file is a local path you will almost certainly need to override. The output DLL is at `src\ExiledToolkit\bin\Release\ExiledToolkit.dll`.

The unit tests cover the toast rules and the page scripts, and need nothing from the game:

```
dotnet test tests/ExiledToolkit.Tests
```

## License

MIT. Copyright (c) 2026 AnExiledDev. See [LICENSE](LICENSE).
