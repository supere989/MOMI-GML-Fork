# Taste to Learn

Taste to Learn makes a completed food or drink consumption discover the item in the Almanac and unlock its recipe when one exists. It uses the game's normal recipe-unlock popup and save data.

This schema-2 package is native to the custom MOMI GML fork and requires installer version `0.91.0` or newer. Install it through that fork like any other folder mod. The patch is validated against Fields of Mistria `0.16.3` and safely refuses to apply if its exact vanilla consumption anchor is not found once.

The hook runs only after consumption completes, so cancelled eating or drinking teaches nothing. Already-known recipes are not unlocked twice.

Do not combine this fork-native package with the separate standalone Taste to Learn installer.
