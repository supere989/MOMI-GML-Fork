# MOMI GML Fork

Experimental, independently testable fork of Mods of Mistria Installer (MOMI).
It is based on upstream MOMI v0.12.6 and adds manifest-declared, anchor-validated
GML source patches for mods such as **Taste to Learn**.

## Important isolation rule

Use `Run-Sandbox-GUI.cmd` or `Run-Sandbox-CLI.cmd` while testing. These launchers
pin all writable locations to this folder:

- Game archive: `sandbox/game`
- Mods: `sandbox/mods`
- Game-facing MOMI config: `sandbox/config`

They do not select the Steam installation or the normal Fields of Mistria AppData
directory. The unmodified upstream source and source archive are retained under
`upstream` and at `momi-v0.12.6-source.zip`.

## Build and test

1. Run `Build.cmd`.
2. Put fork-compatible mods in `sandbox/mods` (Taste to Learn is copied there by
   the build/setup workflow).
3. Run `Run-Sandbox-GUI.cmd`, or use `Run-Sandbox-CLI.cmd` for a repeatable test.
4. Use `Reset-Sandbox.cmd` whenever you want to restore the sandbox archive to its
   vanilla baseline.

The built applications are deliberately named `MOMI-GML-Fork.exe` and
`MOMI-GML-Fork-cli.exe`, and the GUI title says **Experimental**, so they are
visibly distinct from official MOMI.

This local build uses the installed .NET 8 Desktop Runtime (already present on
this system). Keeping the runtime outside the unsigned fork executable avoids an
extract-all packaging pattern that Windows Defender's behavior heuristic can flag.

## Fork CLI path controls

The GUI and CLI understand these fork-only options:

```text
--game-dir <directory>
--mods-dir <directory>
--config-dir <directory>
```

Equivalent environment variables are `MOMI_GAME_PATH`, `MOMI_MODS_PATH`, and
`MOMI_CONFIG_PATH`. Isolation overrides are all-or-none: supply all three. Every
supplied path must exist; a missing or invalid override stops the run instead of
silently falling back to the live Steam or AppData location.

## GML patch manifest format

```json
{
  "minInstallerVersion": "0.90.0",
  "gmlPatches": [
    {
      "id": "author.mod.patch_name",
      "target": "gml/scripts/Player/AriFsm.gml",
      "operation": "insert_after",
      "anchorFile": "patches/anchor.gml",
      "contentFile": "patches/content.gml",
      "expectedMatches": 1
    }
  ]
}
```

Supported operations are `insert_before`, `insert_after`, and `replace_exact`.
Targets are restricted to safe relative paths under `gml/`. The installer rejects
missing patch resources, invalid IDs or paths, already-applied markers, and anchor
match counts other than `expectedMatches`. It validates a mod's complete patch set
in memory before writing any GML target.

The fork version is intentionally `0.90.0`; setting that minimum version prevents
official MOMI 0.12.x from accepting a patch-only mod it cannot install.

## Publishing notes

This fork remains licensed under the upstream GNU GPL license. Keep the upstream
copyright/license, publish the corresponding modified source with binary releases,
and clearly label releases as an unofficial fork. See `UPSTREAM.md` and the bundled
`upstream/LICENCE.txt`.
