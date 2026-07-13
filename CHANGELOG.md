# Changelog

## 1.2.1-gml

- Made common-folder mod detection disabled by default and persisted as an explicit user preference.
- Added a one-time first-launch prompt that explains the local, read-only scan before offering to enable it.
- Added a Detection On/Off switch to Import Mods so the choice can be changed later.
- Prevented disabled detection from scanning or retaining previously detected package results.

## 1.2.0-gml

- Added bounded discovery of MOMI-compatible ZIP packages in common download,
  desktop, documents, and game locations.
- Added a Detected Available list whose selected packages install through the
  existing validated Import Mod and active-profile deployment workflow.
- Changed managed-mod checkboxes to selection controls and added explicit
  Enabled/Disabled toggle switches for active-profile state.
- Added bulk Select All, Clear Selection, Enable Selected, and Disable Selected actions.

## 1.1.2-gml

- Published Linux as a self-contained executable so launching a downloaded file
  does not depend on a globally discoverable .NET runtime.

## 1.1.1-gml

- Displayed the application version in the window title and a persistent lower-left footer.
- Added an Import Mods pane for selecting and reviewing MOMI-compatible ZIP packages.
- Imported packages are copied into the configured mods folder, enabled in the active
  profile, shown in Manage Mods, and deployed through MOMI's normal full-profile install.
- Added conflict checks for invalid packages, duplicate mod IDs, and existing packages.
- Renamed the user-facing application and release artifacts to MOMI - GML Edition.
- Added best-effort Intel and Apple Silicon macOS application bundles, CrossOver/Whisky
  discovery, and manual game-config folder selection.

## 1.0.1-gmlfork

- Removed the bundled example mod; mods are maintained and released from their own repositories.
- Simplified release assets to one directly runnable GUI executable per supported operating system.
- Kept CLI output available for development and isolated validation without shipping it in public releases.

## 1.0.0-gmlfork

- Updated the embedded official MOMI base from v0.12.6 to v0.13.0.
- Adopted upstream's retained-atlas performance improvements for large mod lists.
- Stabilized declarative GML patches, schema-2 deployment declarations, and legacy migration as the 1.0 release line.
- Published framework-dependent Windows and Linux builds that require the .NET 8 Desktop Runtime.

## 0.91.0-gmlfork

- Added manifest schema 2 with explicit deployment mechanism declarations.
- Preserved implicit deployment scanning for legacy schema 1 mods.
- Added opt-in, backed-up migration for safely convertible extracted mods.
- Refused automatic migration for pre-0.12 engine content and undeclared raw GML.

## 0.90.1-gmlfork

- Added an always-available mods folder picker to the main mod list screen.
- Persisted the selected game and mods folders per user on Windows and Linux.
- Preserved environment-variable path overrides for isolated build and runtime tests.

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
