# Changelog

## 0.56.1

- The inventory Mods button and the pause menu buttons no longer rebuild their lists four times a second when nothing changed. That adds up when you run a lot of mods.
- Furniture with moving parts, like the Hydroponics Expanded racks, does less work every frame.
- Made for Survival Log 1.3.26018.

## 0.56.0

- For mod makers: `GameSound` plays sound your mod makes itself, and it follows the game's volume sliders. It's in the README. You won't hear anything new until you have a mod that uses it.

## 0.55.0

- My furniture mods can now have Christmas looks, picked in the Renovation tab like the ones in the game. Each mod gets its looks with its next update. You need the game's free Christmas DLC.
- Mods can now let you color their furniture. Click a placed piece, press **Colors**, and pick a color for each part and for its lights, with patterns, speed and brightness. The first mod to use it is Mood Lighting. You won't see it on anything until you have a mod that uses it.
- For mod makers: `ChristmasLooks` adds a Christmas look to furniture with its own model. It's in the README.
- For mod makers: `FurnitureColors` adds the Colors button to your furniture, and `ColorPicker` opens the picker for anything else. Both are in the README.
- Made for Survival Log 1.3.26018.

## 0.53.1

- Four new styles for the tool buttons: Journal (cream paper and ink), ScrapMetal (steel and orange paint), NightRadio (black and radio green) and ColdSnap (slate and ice blue). Pick one in `HudButtonStyle`.
- New setting `ThemeWindows`: the mods' windows, panels and pop-up messages take the colours of the style you picked for the buttons. It's off until you turn it on, and it changes right away.
- For mod makers: `BaseFurnitureId` lets you add upgrades to a furniture the game already has. It's in the README.
- For mod makers: `FurnitureFacts` tells you what a furniture does, in words ready to show. It's in the README.
- For mod makers: a tool button can name the group it belongs in, and a mod can lay the tool buttons out itself (`arrange` in the README).
- The Toolkit is now in Spanish too. Pick `es-ES` in the `Language` setting, or leave it on `Auto` if your game is in Spanish. My other mods get Spanish with their next versions. This is a machine translation.

## 0.52.0

- When you're short of materials for a furniture upgrade, a new button on the upgrade screen adds the ones you can craft to your workbench queue. It needs Crafting Hub 0.12.0 or newer.
- For mod authors: `FurnitureUpgrades.Crafter` lets your mod craft what an upgrade is short of. It's in the README.

## 0.51.0

- Made for Survival Log 1.3.25706.
- The new look of my mods' windows now lives here, so they all match. You won't notice it until those mods are updated to use it.
- The reward editor in More Rewards' Rewards tab and New Loop Plus' Talents tab has a new look, and it opens, searches and picks rewards much faster. It shows a long list a few rows at a time and only redraws what changed.
- Toasts have the new look too. They're still small and still half see-through over an open window. They're also lighter on the game while they count down.
- The upgrade screen for furniture (the Grow Rack in Hydroponics Expanded uses it) has the new look, and each upgrade in the list now shows pictures of the materials it needs, with a red border on what you're short of.
- For mod authors: `WebPage.Look` gives a page script the shared styles and helpers that redraw only what changed. The steps are in the README.

## 0.50.2

- Fixed: with AetherStorage installed, the Mods button could go missing from the bag screen. Mods that add something to the bag or trade screen through the Toolkit could miss those screens too, such as Trunk Anywhere's Take All to Trunk button.
- AetherStorage swaps the game's bag and trade screens for its own copies and changes their file names. It shouldn't do that. Mods often find a screen by its file name, so renaming it can break any mod that works with that screen. The rename wasn't needed either, because AetherStorage's copy of the shop screen keeps its name. The Toolkit now finds these screens even when they have been renamed.
- For mod authors: `pageAddress` gives you the address of the page in an iframe with the game's file name, even when another mod renamed the file. It's in the README.
- Made for Survival Log 1.2.25264.

## 0.50.1

- Made for Survival Log 1.2.25264.
- Closing a furniture upgrade screen now ends your character's Upgrade action, like closing the planting screen does. Before, it stayed in the list at the bottom left until you cancelled it.
- If an upgraded piece was ever saved without its upgrade info, loading that save now keeps it. Before, the game could drop it from your home.

## 0.50.0

- Made for Survival Log 1.2.25264.
- Mods that add furniture with their own models can now have those models built while a map loads, so placing a piece no longer makes the game stand still for a moment. You won't notice it until those mods are updated to use it.
- For mod authors: `ModelBuilds` builds your furniture models behind the loading screen and logs how long each one took. The steps are in the README.

## 0.49.1

- Made for Survival Log 1.2.24806.
- The upgrade screen now says "Can upgrade" on an upgrade you can build, where it used to say "Ready".

## 0.49.0

- Made for Survival Log 1.2.24806.
- For mod authors: more of what upgradable furniture needs is now in the Toolkit. It shows the parts of a placed piece, makes the settings for what each upgrade costs, and works out what a piece gives back when it is taken down. The steps are in the README.

## 0.48.0

- Made for Survival Log 1.2.24806.
- Mods can now add furniture you upgrade with materials. The upgrade screen shows each upgrade's cost, what you have, what it changes and a picture of the piece with it. You won't see it until a mod that uses it is installed.
- For mod authors: `FurnitureUpgrades` does the button, the screen, the paying and the saving. The steps are in the README.

## 0.47.0

- Made for Survival Log 1.2.24806.
- Each mod can now come with its own translations, so a fix to one mod's text no longer needs a new Toolkit. The Toolkit keeps its own lines. It also keeps the Korean, Japanese, Russian and French lines of ten of my mods for now, so an older version of those mods still shows them.
- With `WriteTranslationFiles` on, each mod's translations get an update copy of their own, such as `_update_from_FloorPlan_ko-KR.json`. The Toolkit's own is now `_update_from_ExiledToolkit_<file>`.
- For mod authors: put your translations in your DLL as `<YourMod>.translations.<code>.json`, and check them in a test with `TranslationCheck.Problems`. The steps are in the README.

## 0.46.0

- Made for Survival Log 1.2.24510.
- Action Speed, Cooking Hub, Crafting Hub, Defense Manager and Wind Power now come in Korean, Japanese, Russian and French too. These are machine translations, so some lines may read a little off.
- Wind Power's turbine names and descriptions follow the game's language pack. The game has no French pack, so in French only Wind Power's settings and Mod Manager notes are translated.
- In Korean, Japanese and French, Mod Manager's line for the version you have is reworded, since Defense Manager uses the same line for Survival Points.
- The Remove button has a new word in Korean and Japanese that also fits taking down a trap.

## 0.45.0

- Made for Survival Log 1.2.24510.
- Floor Plan now comes in Korean, Japanese, Russian and French too. These are machine translations, so some lines may read a little off.
- In Russian, the reward editor's Medium and High choices now read right.

## 0.44.0

- Made for Survival Log 1.2.24510.
- More Rewards, Stacking and Exposure now come in Korean, Japanese, Russian and French too. These are machine translations, so some lines may read a little off. My other mods still show English in these languages for now.
- In Russian, the reward editor's exposure effects now use the same word as Exposure.

## 0.43.1

- Made for Survival Log 1.2.24510.
- Fixed a few translated lines. The reward editor's airdrop now asks for the kind of supplies in every language, and some French and Russian buttons and badges are shorter or read better.
- French lines no longer wrap just before punctuation like a colon or a percent sign.

## 0.43.0

- Made for Survival Log 1.2.24510.
- Exiled's Toolkit and Mod Manager now come in Korean, Japanese, Russian and French. They show in that language when the game uses its language pack. These are machine translations, so some lines may read a little off. Other mods still show English in these languages for now.
- New setting, `Language`, under Translations. `Auto` follows the game's language pack. Pick a language to show the mods in it whatever language the game is in. The game has no French pack, so this is how to get French. `Off` shows the mods in English, or in Chinese while the game is in Chinese. Changes show right away.
- When a translation someone wrote and a machine translation both have a line, the one someone wrote wins.

## 0.42.1

- Made for Survival Log 1.2.24510.
- A translation file with the same line written twice no longer stops every other translation file from loading. The bad file is left out, and the report says why.
- A translated line with a stray { or } is left out, so it can't break the mod that shows it.

## 0.42.0

- Made for Survival Log 1.2.24510.
- The Toolkit can now carry translations of the mods that players send in. None come with it yet. If you make your own translation file, it always wins over one that comes with the Toolkit.
- With `WriteTranslationFiles` on, each translation that comes with the Toolkit also gets an update copy, `_update_from_toolkit_<file>`, so a translator can pick it up and carry on.
- The translation report in the Translations folder now says who made each file.

## 0.41.2

- Made for Survival Log 1.2.24510.
- In Chinese, when toasts stack up, the cards behind the front one list their items with the Chinese list comma.
- In Chinese, a game effect with no name yet shows its numbers in the reward editor with the Chinese comma between them.

## 0.41.1

- Made for Survival Log 1.2.24510.
- In Chinese, lists in the reward editor, such as the days in More Rewards' Rewards tab, use the Chinese list comma between items, the way the game writes its lists.

## 0.41.0

- Made for Survival Log 1.2.24510.
- For mod makers: a tab that draws with the reward editor can keep its words in C#, so a translation pack changes them on screen too.

## 0.40.0

- Made for Survival Log 1.2.24510.
- The reward editor in New Loop Plus' Talents tab and More Rewards' Rewards tab shows its names, labels and buttons in your translation pack's language, for every line the pack translates. The text it writes into the game's reward files stays in English and Chinese, since those are the only languages the game reads there.
- In Chinese, the reward editor's lists use Chinese commas, and a few labels that had two wordings now read the same everywhere.

## 0.39.0

- Made for Survival Log 1.2.24510.
- For mod makers: a count can have a decimal, such as "1.5 days", and still get the right form in every language.

## 0.38.0

- Made for Survival Log 1.2.24510.
- For mod makers: a page can now style the number in a count, such as making it bold, and still get "1 seed" and "2 seeds" right in every language.

## 0.37.0

- Made for Survival Log 1.2.24510.
- For mod makers: a page that reads its words by name can now show counts, such as "1 save" and "2 saves", in any language.

## 0.36.1

- Made for Survival Log 1.2.24510.
- Big counts in mods' text get a comma between thousands, such as 4,433 items.

## 0.36.0

- Made for Survival Log 1.2.24510.
- For mod makers: `WordsDue` keeps track of which words a page already has, for a mod that sends its own calls to a page, so the words go only when the language or the translation changes.

## 0.35.0

- Made for Survival Log 1.2.24510.
- For mod makers: `PageWords.ScriptForBoth()` sends a page its words in English and Chinese at once, for a page with its own language switch, such as a Mod Manager tab.

## 0.34.1

- Made for Survival Log 1.2.24510.
- Fixed a rare case where a mod window could get its words in the wrong language.

## 0.34.0

- Made for Survival Log 1.2.24510.
- For mod makers: `JoinTexts` joins lists and sentences the way each language writes them, so a translation can change the comma between items or the space between sentences. `PageWords` also takes lines a page reads by names of its own, so those pages follow a translation too.

## 0.33.0

- Made for Survival Log 1.2.24510.
- If you play with a community translation pack, mods built on the Toolkit can now show their text in your language too. Put a translation file for the mods in `BepInEx\config\ExiledToolkit\Translations`. A line the file doesn't translate shows as it did before.
- New setting for translators, `WriteTranslationFiles` (off by default). It writes a template with every line the mods show, and for each translation file you already have, a copy that marks what is new or changed.
- Mods menu and pause menu buttons from other mods show in your translation too.
- For mod makers: `GameText` puts your item names and descriptions in every text table the game uses, the translation pack's included, so pack players see your names and not raw keys. `GameText.Change` adds your sentence to a line the game already has, such as a quest text. `Phrase.With` fills a phrase's slots with other phrases, so a line like "Unpack {0}" is translated part by part, and `Say` picks a phrase you pass it. `PageWords` and `ExiledText` let a page script keep only its English, and `TextsCheck` checks your Texts classes in your tests.

## 0.32.5

- Made for Survival Log 1.2.24330.
- Mod hotkeys no longer fire while you type a pet name.

## 0.32.4

- Made for Survival Log 1.2.24311.
- Items another mod moves into a shopping bag now stay soaked if they were soaked, and animals stay as they were.

## 0.32.3

- Small speed up: the toasts and the Mods menu read the time in a cheaper way.
- Made for Survival Log 1.1.21671.

## 0.32.2

- Fixed: if the game's camera update ever failed while you were typing in a mod's text box, the WASD camera keys could stay dead until a restart. They come back now.
- For mod makers: a tagged storage move no longer "moves" a stack from a shopping bag into that same bag.
- Made for Survival Log 1.1.21671.

## 0.32.1

- Fixed: in the shop, the Shopping Cart tab was squeezed onto two lines by the Mods button next to it. It stays on one line now.
- Fixed: in the bag, the Mods button squeezed Load All, Discard All and Auto Organize onto two lines each on a narrow bag. Their labels stay on one line now.
- Fixed: the bag's Mods button sometimes showed up in front of Load All. It always sits just before Auto Organize now.
- Made for Survival Log 1.1.21671.

## 0.32.0

- For mod makers: `fitWidth: true` in `ExiledUi.size` draws a screen that fills the window smaller than 100% when the window is too narrow for it, like the game does with its pages on a small screen. Neighbor Basket's station uses it, so its list keeps room for item names on a smaller screen.
- Made for Survival Log 1.1.21671.

## 0.31.0

- For mod makers: `TaggedStorage` puts items into the home storage the player tagged for them, best match first, the way their robots do. It never uses a storage with no tags or tags for other things. What doesn't fit goes into the shopping bags by the front door, or stays where it is.
- For mod makers: `TaggedStorage.Storages` lists every home storage with its tags and how full it is, and `ShoppingBagStacks` lists what sits in the shopping bags with the tags that would take each stack. `TagsOf` gives those tags for any item.
- Made for Survival Log 1.1.21671.

## 0.30.2

- Reward editor: an effect with no name no longer shows 0.05 as 5% when the card says something like "15% faster".
- Reward editor: the game's card text shows the last level in Chinese when only the Chinese text changes between levels.
- Reward editor: "Some devices use more power" calls its box "More power use", so it no longer reads like the solar and diesel effects.
- Made for Survival Log 1.1.21271.

## 0.30.1

- Reward editor: in More Rewards, an airdrop says what it drops, such as "2 random Snacks", and you can pick what it drops from the list. Before, it read "Group 201" and the list was empty.
- Made for Survival Log 1.1.21271.

## 0.30.0

- Reward editor: every effect the game's rewards use now has a name, in English and Chinese, with boxes that say what each number does. Before, 173 of them showed as an unnamed game script with raw numbers.
- Reward editor: an effect's page shows what the game's cards say about it, for up to three rewards that use it, with the numbers per level when the game lists them.
- Reward editor: an effect that still has no name numbers its boxes from 1, shows a fraction as a percent when the game's cards write it as one, and reads "Number 1: -30%" instead of "Number 0 0.3".
- For mod makers: `gameCardsHtml(f)` draws the game's card text for an effect, and `RAW_NOTE` is the note for an effect with no name. Put each game reward's `levelText` in `T.st.byId` so the cards show the numbers per level. An effect added with an id already in the list replaces it.
- Made for Survival Log 1.1.21271.

## 0.29.0

- Reward editor: in More Rewards, the totals follow how the game counts each effect. Most effects add up. Discounts on short-life supplies and on big items multiply, so two levels of 10% off make 19% off. Furniture and settlement discounts add up. Start with a skill level counts only the highest level, so levels of 1 and 2 give 2, where 0.28.1 showed 3.
- Reward editor: in More Rewards, a new effect starts at the same number on every level, since the levels below already count. Better solar panels starts at 20% each level, so level III gives 60% in total.
- Reward editor: in More Rewards, the card text from level II on says what the player has in total, such as "In total: +30%." The effect list shows each level's number and the totals too.
- Reward editor: in More Rewards, Higher loan limit and Backpack keeps food longer give a raise per level: +300 to the loan limit, or 100% longer shelf life. Before, they read as the result of one level alone (800, 2x), which was wrong from level II on.
- For mod makers: set `T.levelsAddUp` before you call `ExiledEditor.make(T)`. `plainDesc` gives the card text without totals, so you can still tell text the editor wrote before 0.29.0.
- Made for Survival Log 1.1.21271.

## 0.28.1

- Reward editor: in More Rewards, the levels table shows what each level gives in total. Each level adds to the ones before it, and many of the game's cards only say what that one level adds. Sunlight Collection read 15% on every level, when all three together give 45%.
- For mod makers: set `T.levelsAddUp` when your levels add up. `addsUp` and `totalText` give the totals for your own tables.
- Made for Survival Log 1.1.21271.

## 0.28.0

- For mod makers: `Claims.AddedTo` reports the entries a mod adds to a list or text that other mods add to as well, such as a shop's stock. Mod Manager doesn't count two mods that each add their own entries as a clash. `Claims.TookOut` takes the report back.
- Made for Survival Log 1.1.21271.

## 0.27.0

- Reward editor: a reward you have not changed shows each of its levels, with what it costs and what it does. Click a level to see its card.
- Fixed: in the reward editor, an empty list still had a reward open next to it. With nothing changed yet, the list of your changes showed the first of all rewards.
- Fixed: in the reward editor, a game reward you reset in the list of your changes stayed open after it left the list.
- For mod makers: `keepSelectionInView` keeps the open reward in the current view. Call it after you change the view or reload the list.
- Made for Survival Log 1.1.21271.

## 0.26.0

- Reward editor (New Loop Plus' Talents tab and More Rewards' Rewards tab): a search box finds rewards by name, description or number, in English or Chinese. Enter opens the first one found, Up and Down move through the list and Esc clears the search.
- Reward editor: the list and the editor fit the Mod Manager window, so nothing hides under its buttons and the page no longer scrolls on its own.
- Reward editor: a picked reward scrolls into view in the list, and the editor starts at the top when you pick another one.
- Reward editor: effect text says "1 hour" and "1 day" instead of "1 hours" and "1 days".
- Reward editor: SAVE lights up as soon as you start typing a number.
- Fixed: in the reward editor, the next click after you typed a number did nothing, so clicking SAVE right away did not save.
- Fixed: in the reward editor, Tab after typing a number lost the cursor. It moves to the next box now.
- For mod makers: the game key that `GameKeys.All()` returns is now called `GameHotkey`. It was called `GameKey`, the same name as a class in the game, so a mod that used both could not be built.
- Made for Survival Log 1.1.21271.

## 0.25.0

- For mod makers: a mod can now report what it changes in the game that Harmony doesn't keep track of: rows it adds to the game's tables, values it writes into them, native hooks and changed code. Mod Manager uses this to find two mods that change the same thing. Reporting doesn't change anything in the game.
- For mod makers: mods can now read the keys the player set in the game's settings, so a mod can tell when one of its keys is also a game key.
- Made for Survival Log 1.1.21271.

## 0.24.0

- For mod makers: the reward editor that New Loop Plus' Talents tab and More Rewards' Rewards tab both use is now part of the Toolkit, so a fix to it reaches both tabs. A mod sends it with its own page script through `WebPage.ToolkitScripts`.
- Made for Survival Log 1.1.21271.

## 0.23.1

- Fixed: in a shared game, a toast a mod showed from outside the game's main loop could go to the wrong player. It now shows on the host's screen.
- Fixed: if a toast for a friend can't be sent, it now shows on the host's screen instead of causing an error in the mod that showed it.
- Made for Survival Log 1.1.21271.

## 0.23.0

- For mod makers: mods can now work in a shared game. A mod can tell whether this copy is the host, send messages between its copies on each player's game, do something on the host as a friend's character, and turn item and agent ids between a friend's copy and the host's. It also hears when a friend joins or leaves. Multiplayer 0.9.0 connects this. Multiplayer is still in development and isn't out yet. Without it every call acts as if you play alone.
- In a shared game, a toast a mod shows on the host for a friend's action now shows on that friend's screen instead of the host's. Clicking it works too.
- Made for Survival Log 1.1.21271.

## 0.22.0

- Mods can now tell when other people play in the same game. Multiplayer 0.7.0 reports them, and Time Control 0.11.0 uses it so it doesn't pause a game someone else is playing in. Multiplayer is still in development and isn't out yet.
- Mods can now hold a speed the speed buttons don't have. Time Control and Multiplayer both use it.
- Made for Survival Log 1.1.21271.

## 0.21.0

- Other mods can now use the Toolkit to turn their settings into a short code you can paste in a chat, the same kind of code Mod Manager uses for profiles. Profile codes you already shared keep working.
- Made for Survival Log 1.1.20719.

## 0.20.1

- The setting descriptions and the Mod Manager description are clearer and easier to read. The note about holding a toast now says its time stops for up to 15 seconds.
- Made for Survival Log 1.1.20719.

## 0.20.0

- More shared parts for other mods: running a script in the game's web UI and reading its result, placing a hook before or after other mods' hooks, and log options for error lines, a log file that starts empty each time the game starts, and writing each line to disk right away.
- Made for Survival Log 1.1.20719.

## 0.19.0

- **Warning:** if you use Mod Manager, update it to 0.14.1 or newer together with the Toolkit. Older Mod Manager versions lose their Mods screen with this Toolkit.
- Other mods can now use the Toolkit's shared parts instead of carrying their own copies: page messages, page scripts, log files, the hotkey and click locks while a window is open, item names, the game's icons, a per-mod UI size setting, a HUD button that stays in place, and more. One hook now serves page messages for every mod, so the game does less work per message.
- Typing in Chinese in a mod's text box now works the same in every mod window.
- Made for Survival Log 1.1.20719.

## 0.18.0

- Other mods can now draw their own panels and bars in your HUD button style. Vital Signs 0.8.0 uses this to match its bars and tips to the style you pick.
- Made for Survival Log 1.1.20151.

## 0.17.0

- A text setting that holds a number, or a decimal setting, can now be a world rule too. Customizable Difficulty uses this so a world can keep its own difficulty values, set from the Mod Manager.
- Made for Survival Log 1.1.20151.

## 0.16.0

- Mods can now let a world set its own value for a setting, while other worlds and the settings file keep the global one. Customizable Difficulty uses this for the world rules of installed mods.
- Made for Survival Log 1.1.20151.

## 0.15.0

- Mods that add to the inventory's Mods menu can now also list their entries on the station screens (workbench, stove, drone hub and the rest) and show a hotkey next to an entry. Unpack All 0.9.0 adds its entries this way.
- Made for Survival Log 1.1.20151.

## 0.14.1

- Fixed: the pause (Esc) menu could still run off the bottom of the screen. When a button came or went, or the window changed size, the menu could go back to full size. It now stays fitted every time.
- Made for Survival Log 1.1.20151.

## 0.14.0

- Fixed: with several mods adding buttons to the pause (Esc) menu, the bottom buttons, Save & Exit among them, ran off the screen. The menu now shrinks its buttons, gaps and text just enough that every button fits, down to half size. Past that, the button list scrolls. A menu that already fits stays at its normal size.
- Mods now add their pause menu and title screen buttons through the Toolkit, so they all fit together and look like the game's.
- Made for Survival Log 1.1.20151.

## 0.13.1

- The HUD's tool buttons sit a little higher, so the bottom row no longer covers the quick actions bar above the action queue. This holds at every `HudButtonSize`.
- Made for Survival Log 1.1.20151.

## 0.13.0

- The HUD's tool buttons have a new look. That covers the buttons mods add there and the game's phone and bag. Pick it with `HudButtonStyle`: Lamplight (dark brown, each tool's icon in its own colour, the default), FieldKit (olive canvas with stitching, buttons that press down like keys), Signal (each tool lit up in its own colour) or Classic (the game's grey buttons).
- New icons for the phone, the bag and the buttons of Trap Hub, Package Bank, Field Guide, Farm Hub, Defense Manager, Machines, Power Manager and Storage Hub. Other buttons keep their own icon.
- `HudIconColours` draws every icon in one colour instead of one per tool, and `HudButtonExtras` gives Lamplight and Signal the extra details of FieldKit: buttons that press down like keys, a striped edge on a button with something new, stamped number badges and tooltips that look like paper tags.
- Changes to any of these three settings show right away.
- Made for Survival Log 1.1.20151.

## 0.12.0

- While you type in a mod's text box, such as a search box, the keys no longer reach the game: letters no longer open panels or take a photo, and WASD no longer moves the camera. This works for every mod's boxes without the mod doing anything. Click the world to leave the box.
- Mods can ask the Toolkit whether you are typing, to skip their own hotkeys while you are.
- Made for Survival Log 1.1.20151.

## 0.11.3

- Toasts shown over an open window are half see-through, so the window under them stays readable. Clicks there still go through them to the window.
- Made for Survival Log 1.1.20151.

## 0.11.2

- Fixed: a mod window that redraws itself, such as a bench or storage window, could show too big for the screen after a redraw at a large UI size.
- Fixed: a window opened for the first time at a large UI size no longer flashes too big for one frame before it fits.
- Fixed: one mod handing the Toolkit a bad window could stop every other mod's windows from following the UI size.
- The UiScale description now says that large windows, such as the Mods screen, grow only a little past about 110.
- Made for Survival Log 1.1.20151.

## 0.11.1

- Toasts now show over open windows, such as a bench, instead of hiding until the window closes. Clicks there go through the toast to the window.
- Made for Survival Log 1.1.19611.

## 0.11.0

- New: the HUD button size setting (`HudButtonSize` under Interface) draws the column of tool buttons on the left of the HUD smaller or bigger, from 50% to 150%. It covers the buttons mods add and the game's phone and bag. It starts at 80%. Set it to 100 for the game's normal size.
- Mods can have a UI size setting of their own, which overrides `UiScale` for that mod's windows. Each mod gets it once it is updated for it.
- For mod authors: `ModUiSize.Set` and `{ mod: "<name>" }` in `ExiledUi.size`. See "UI size" in the README.
- Made for Survival Log 1.1.19611.

## 0.10.0

- New: the UI size setting (`UiScale` under Interface) draws mod windows, panels and toasts bigger or smaller, from 75% to 200%. Changes show right away, without restarting the game.
- A mod window that would run off the screen at a bigger size is drawn as big as still fits.
- Toasts follow the UI size now. Each other mod's windows follow it once that mod is updated for it.
- For mod authors: hand a panel your page script draws to `ExiledUi.size` and it follows the player's UI size, and `ExiledUi.zoomAt` gives the size a tooltip should take to match the panel under it. See "UI size" in the README.
- Made for Survival Log 1.1.19611.

## 0.9.2

- Fixed: the phone was very laggy since 0.9.1. Mod apps still go into the dock as soon as the phone opens.
- The HUD buttons, the toasts and the Mods button do much less work while you play, so the game runs more smoothly with several mods installed.
- Made for Survival Log 1.1.19611.

## 0.9.1

- Mod apps on the phone are in the dock the moment the phone opens, instead of showing up a moment later.
- Made for Survival Log 1.1.19611.

## 0.9.0

- The Mods button is now in the bag panel of the workbench, stove, ration press, greenhouse, drone hub, brewing barrel, dye vat, rat cage, material rack and shop screens, as well as the inventory. It lists the actions that work there. The shredder and the drone trade are left out.
- For mod authors: page-script entries in the shared menu can ask to be listed on those screens too (`stations: true`). Entries added with `ModsMenu` stay on the inventory.
- Made for Survival Log 1.1.19611.

## 0.8.0

- New: mod apps on the phone go into the dock at the bottom, after the game's apps, instead of stacking in the middle of the home screen over the notifications. Past four apps the dock shows rows of four.
- For mod authors: mark a phone app with `data-etk-phone="<order>"` to have it placed in the dock.
- Made for Survival Log 1.1.19131. Also works on 1.1.19611.

## 0.7.0

- New look for every mod's toasts, in the gold style of the newer mod windows: warm brown cards, a coloured edge for the kind of notice, a gold count badge, and a thin bar along the bottom that shows how long the toast has left. The bar stops while the pointer rests on the toast.
- For mod authors: `ToastRequest.Items` lists the items a toast is about. They show as small chips with picture, name and amount on the toast the pointer rests on, and as one line of text on the cards behind it. Two toasts merge only when their items match too.
- Made for Survival Log 1.1.19131.

## 0.6.0

- New: the HUD's tool buttons stay four high. When mods add enough buttons that the column on the left would grow past four, the rest go into a second column to its right, filled top to bottom. The phone and bag stay in place, and toasts move right to make room for the wider column.
- For mod authors: mark a HUD button with `data-etk-dock="<order>"` to set its place in the layout.
- After a game update, Mod Manager can now tell you when this mod might need an update.
- Made for Survival Log 1.1.19131.

## 0.5.0

- New: the inventory's "Mods" dropdown. Mods that need it, such as Loot All Pre-Disaster, add their entries to it through the Toolkit. Storage Hub and Unpack All put their entries under the same button.
- For mod authors: `ModsMenu.Add` puts an entry in the dropdown, with English and Chinese text, an icon, and a rule for when it shows.
- Toast settings apply right away when changed in the Mod Manager: the position, the time on screen, how many show at once, and the off switch.
- The Mod Manager shows the Toolkit with its name in Chinese, a description and its GitHub page, in the Libraries group.

## 0.4.0

- For mod authors: `LiveSettings.Watch` applies a mod's settings while the game runs, once per frame on the main thread, and tells the Mod Manager the setting needs no restart. The Mod Manager 0.4.0 needs this version.
- For mod authors: `ItemValues` reads and writes the item list and item amount strings behind the Mod Manager's item pickers.

## 0.3.0

- No visible change. Mod Manager needs this version.

## 0.2.2

- First release.
- A shared library for my Survival Log mods that shows their short notices (toasts) next to the HUD.
- On its own it does nothing you can see. Install it when another mod says it needs it.
