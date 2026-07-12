# MOMI - GML Edition validation results

Validated 2026-07-12 against official MOMI v0.13.0 and .NET 8.

## Automated validation

- Installer-library tests: 92 passed, 0 failed.
- Avalonia headless GUI tests: 7 passed, 0 failed.
- GML patch coverage includes supported operations, exact match counts, path safety,
  duplicate IDs and markers, missing resources, newline preservation, and atomic
  multi-target validation.
- Schema coverage includes explicit schema-2 deployments, legacy schema-1 behavior,
  extracted-mod migration, ZIP migration, and migration backups.
- Settings coverage includes persistent game/mods paths and environment overrides.
- Import coverage includes ZIP validation, duplicate-ID conflicts, active-profile
  enablement, and title/footer/navigation bindings.
- NuGet vulnerability audit reports no direct or transitive package vulnerabilities.

## Cross-platform builds

- Linux x64 self-contained GUI and CLI publish: passed, including launch without
  `DOTNET_ROOT` or a system-wide .NET runtime.
- Windows x64 GUI and CLI publish: passed by cross-build; GitHub Actions validation
  is configured for the renamed artifacts.
- macOS ARM64 and x64 self-contained `.app` bundle publish: passed by cross-build;
  runtime behavior remains community-tested.
- CLI `--version`: `MOMI - GML Edition 1.1.2-gml (file version 1.1.2.0)`.
- Public release packaging exposes a directly runnable GUI executable on Windows
  and Linux and a zipped `.app` bundle on macOS; development CLI output remains in
  the build workspace.

## Isolation

Runtime path overrides require explicit game, mods, and config directories and
reject missing or partial overrides. Installer tests use temporary archives or the
ignored `sandbox/` workspace; no live Steam installation or user AppData is part of
the repository or automated test inputs.
