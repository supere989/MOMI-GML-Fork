# Changelog

## 0.90.0-gmlfork

- Based the fork on official MOMI v0.12.6.
- Added JSON/TOML `gmlPatches` manifest declarations.
- Added anchor-validated `insert_before`, `insert_after`, and `replace_exact` GML operations.
- Added path traversal, duplicate ID/application, missing-resource, and match-count safeguards.
- Added explicit game, mods, and config directory overrides for isolated testing.
- Branded GUI, CLI, assemblies, and version separately from official MOMI.
- Switched from upstream's extract-all self-contained bundle to a framework-dependent
  single file, avoiding managed-runtime extraction and a Windows Defender behavior
  false positive. The fork requires the .NET 8 Desktop Runtime.
- Disabled official-MOMI update notices in the experimental fork.
- Corrected UTF-8 ZIP text writes so multibyte content and shorter replacements are safe.
- Removed an unused vulnerable Magick.NET dependency and updated ImageSharp, SharpCompress,
  and Avalonia within compatible release lines; the NuGet audit is clean.
- Added the fork-native Taste to Learn example mod and an isolated vanilla sandbox.
