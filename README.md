# MOMI - GML Edition

An independently testable GML-focused edition of Mods of Mistria Installer (MOMI).
It is based on upstream MOMI v0.13.0 and adds manifest-declared, anchor-validated
GML source patches for behavior mods.

## Important isolation rule

Use `Run-Sandbox-GUI.cmd` or `Run-Sandbox-CLI.cmd` while testing. These launchers
pin all writable locations to this folder:

- Game archive: `sandbox/game`
- Mods: `sandbox/mods`
- Game-facing MOMI config: `sandbox/config`

They do not select the Steam installation or the normal Fields of Mistria AppData
directory. The unmodified upstream source and source archive are retained under
`upstream` and at `momi-v0.13.0-source.zip`.

## Build and test

1. On Windows, run `Build.cmd`. On Linux, run `./Build.sh`. On macOS, run
   `./Build.sh --runtime osx-arm64 --package` for Apple Silicon or substitute
   `osx-x64` for Intel.
2. Put compatible test mods in `sandbox/mods`.
3. Run `Run-Sandbox-GUI.cmd`, or use `Run-Sandbox-CLI.cmd` for a repeatable test.
4. Use `Reset-Sandbox.cmd` whenever you want to restore the sandbox archive to its
   vanilla baseline.

Build output is separated by runtime under `dist/win-x64`, `dist/linux-x64`,
`dist/osx-arm64`, or `dist/osx-x64`.
The `--package` option copies only the GUI executable to `release/` on Windows
and Linux. On macOS it creates a ZIP containing the required `.app` bundle.
The applications are deliberately named `MOMI-GML-Edition` and
`MOMI-GML-Edition-cli` (with `.exe` on Windows), and the GUI title says
**Experimental**, so they are visibly distinct from official MOMI.

Use the GUI's **Import Mods** pane to install compatible ZIP packages. Optional
local detection is off by default and explained in a one-time first-launch prompt.
When enabled, MOMI scans Downloads, Desktop, Documents, and the configured game
folder and lists validated, unmanaged packages under **Detected Available**. The
scan is read-only and checks only those folders and one child level; nothing is
copied until installation. **Browse ZIPs** remains available when detection is off.
**Install Selected** copies checked packages into the configured
mods folder, enables them in the active profile, refreshes **Manage Mods**, and
installs the complete enabled profile into the configured game archive. Existing
packages are never silently overwritten; remove the managed copy before importing
a replacement.

In **Manage Mods**, a checkbox selects a mod for bulk actions. The labeled
**Enabled/Disabled** switch controls whether that mod is active in the current
profile. Selection alone never changes or deploys profile state.

Building requires the .NET 8 SDK. Linux and macOS packages are self-contained so
downloaded applications do not depend on a globally discoverable .NET runtime.
Windows remains framework-dependent and uses the installed .NET 8 Desktop Runtime;
keeping the runtime outside that unsigned executable avoids an extract-all packaging
pattern that Windows Defender's behavior heuristic can flag.

Pull requests are tested and published on Ubuntu, Windows, and macOS in GitHub
Actions.

Pushing a version tag such as `v1.1.1` runs the release workflow. The tag must
match the `<Version>` value in the GUI project. After all four platform builds
pass, GitHub publishes the Windows executable, Linux executable, Apple Silicon
ZIP, and Intel Mac ZIP to a release with generated notes.

## Best-effort macOS support

Fields of Mistria does not currently ship a native macOS build. The macOS MOMI
application therefore manages a Windows installation inside CrossOver or Whisky.
It searches common bottle locations, while the game, mods, and game-config folders
can all be selected manually when automatic discovery is incomplete.

macOS packages are self-contained `.app` bundles delivered in ZIP files for Apple
Silicon and Intel. They are unsigned and not notarized because this project has no
Apple signing environment. Gatekeeper may require the user to explicitly approve
the application. Automatic game restart is disabled on macOS; restart the game
through CrossOver or Whisky after deployment. macOS support is maintained through
CI compilation and community issue reports rather than hardware validation.
Use the repository's **macOS compatibility report** issue form for problems and
include the macOS version, CPU architecture, compatibility-layer version, bottle
name, configured paths, and MOMI log output.

## CLI path controls

The GUI and CLI understand these edition-specific options:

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
  "minInstallerVersion": "0.91.0",
  "manifestVersion": 2,
  "deployments": ["gmlPatches"],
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

Manifest schema 2 also declares active installer mechanisms in a `deployments`
array. Supported values are `images`, `toml`, `json`, `points`, `mist`,
`gmlPatches`, `outfits`, `furniture`, and `locations`. Schema 1 mods retain the
legacy behavior of running every applicable file scanner. The GUI can migrate an
extracted schema 1 mod by detecting these mechanisms and backing up its manifest;
pre-0.12 engine mods and undeclared raw GML require manual conversion.

The stable GML Edition release line starts at `1.0.x`; schema-2 support first appeared in `0.91.0`, so that minimum version prevents
official MOMI 0.12.x from accepting a patch-only mod it cannot install.

## License and source

MOMI - GML Edition is an unofficial modified version of
[Mods of Mistria Installer](https://github.com/Garethp/Mods-of-Mistria-Installer)
and is distributed under the upstream GNU General Public License, version 3.
See [LICENCE.txt](LICENCE.txt) for the verbatim license,
[LICENSE_POLICY.md](LICENSE_POLICY.md) for the repository's compliance rules, and
[UPSTREAM.md](UPSTREAM.md) for the exact upstream base and modification provenance.

Every binary release is built from a public version tag. The matching tagged tree
and GitHub source archives provide the corresponding modified source at no charge.
Releases must retain upstream notices, identify this edition as modified, and link
directly to both the license and tagged source.
