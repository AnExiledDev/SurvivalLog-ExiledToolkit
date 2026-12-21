# Translations that come with the Toolkit

Each `.json` file here is a translation of the mods that a player sent in. It is built into the DLL, so everyone who plays in that language gets it. A player's file in `BepInEx\config\ExiledToolkit\Translations` always wins over one from here.

To add one:

1. Name the file after its language code, such as `ko-KR.json`, and put it here.
2. Check that `"name"` and `"author"` are filled in. The author goes in the changelog.
3. Run the tests. `Every_translation_that_comes_with_the_Toolkit_reads_clean_and_credits_its_translator` fails on any line the Toolkit would leave out, and says why.
4. Add the language and the translator to "Translations that come with the Toolkit" in the main README, and to the changelog.
