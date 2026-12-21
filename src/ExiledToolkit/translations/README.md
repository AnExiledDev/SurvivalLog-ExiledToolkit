# Translations that come with the Toolkit

Each `.json` file here is a translation of the mods. It is built into the DLL, so everyone who plays in that language gets it. A player's file in `BepInEx\config\ExiledToolkit\Translations` always wins over one from here.

A file with `"machine": true` is a machine translation. A file without that line wins over it, line by line. So when a player sends in fixes for some lines of one, add their file next to it under a new name, such as `ko-KR-<translator>.json`, and leave the machine file alone. If they checked the whole file, replace the machine file and drop the `"machine"` line.

To add one:

1. Name the file after its language code, such as `ko-KR.json`, and put it here.
2. Check that `"name"` and `"author"` are filled in. The author goes in the changelog.
3. Run the tests. `Every_translation_that_comes_with_the_Toolkit_reads_clean_and_credits_its_translator` fails on any line the Toolkit would leave out, and says why. `Every_Toolkit_line_in_a_shipped_translation_still_has_the_English_the_Toolkit_shows` fails on a Toolkit line whose English changed after the file was made.
4. Add the language and the translator to "Translations that come with the Toolkit" in the main README, and to the changelog.
5. To see it in game, pick its code in the Toolkit's `[Translations] Language` setting. That works even when the game has no pack for the language.
