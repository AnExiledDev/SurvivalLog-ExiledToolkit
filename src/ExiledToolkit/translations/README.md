# The Toolkit's translations

Each `.json` file here is a translation of the Toolkit's own lines. It is built into the DLL, so everyone who plays in that language gets it. Every other mod keeps its lines in a `translations` folder of its own, and this page goes for those too. A player's file in `BepInEx\config\ExiledToolkit\Translations` always wins over a built-in one.

`../older-translations` has the lines of ten other mods, as Toolkit 0.46.0 had them. They are for players who have a version of those mods from before the mods had their own, and lose to every other translation. Don't change them. Delete the folder a few releases from now.

A file with `"machine": true` is a machine translation. A file without that line wins over it, line by line. So when a player sends in fixes for some lines of one, add their file next to it under a new name, such as `ko-KR-<translator>.json`, and leave the machine file alone. If they checked the whole file, replace the machine file and drop the `"machine"` line.

To add one:

1. Name the file after its language code, such as `ko-KR.json`, and put it here.
2. Check that `"name"` and `"author"` are filled in. The author goes in the changelog.
3. Run the tests. `Every_Toolkit_line_has_a_translation_in_every_language_the_Toolkit_comes_in` fails on any line the Toolkit would leave out, a line with no translation, or one whose English changed after the file was made, and says which.
4. Add the language and the translator to "Translations you already have" in the main README, and to the changelog.
5. To see it in game, pick its code in the Toolkit's `[Translations] Language` setting. That works even when the game has no pack for the language.
