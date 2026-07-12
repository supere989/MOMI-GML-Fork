# MOMI GML Fork validation results

## Current native Linux validation

Validated 2026-07-12 against Fields of Mistria 0.16.3 and the script-free Taste to Learn 1.1.0 package.

The 1.0.0 release is based on official MOMI v0.13.0 and retains its atlas-cache performance update.

- The exact confirmed-consumption anchor matched once in the vanilla archive.
- The fork installed exactly one marked Taste to Learn block.
- A deliberate bad runtime-test anchor caused a nonzero exit and restored the
  complete archive byte-for-byte.
- The updated runtime test launched through the native Maybe-engine executable,
  consumed locked Deviled Eggs, and reported `All tests passed successfully!`.
- The test verified both persistent outcomes: the item became acquired and its
  recipe became unlocked.
- The live Steam archive was not modified. Its SHA-256 remained
  `AB1196CBB7E93C14DC459C5A518212080E8056DF45FB86BCDA3BAF84E3AF7611`.

## Earlier Windows validation

Validated 2026-07-11 on Windows x64 against Fields of Mistria 0.16.2.

## Automated and build validation

- Library tests: 86 passed, 0 failed.
- GUI headless tests: 6 passed, 0 failed, including mods-folder picker visibility,
  settings persistence, and schema-migration visibility coverage.
- NuGet vulnerability audit: 0 reported direct or transitive vulnerabilities.
- GUI publish startup smoke test: passed.
- CLI `--version`: `MOMI GML Fork 1.0.0-gmlfork (file version 1.0.0.0)`.
- A benign local RAR was opened and enumerated successfully through the upgraded
  SharpCompress API.

## Isolated installer validation

- Taste to Learn installed into `sandbox/game/assets.zip` with exit code 0.
- The 1.0.0 CLI installed Taste to Learn 1.1.0 by Kalypso706 with exactly one GML patch marker.
- A second install also passed, confirming repeatable reset-and-reapply behavior.
- The installed target contains exactly one begin marker, one end marker, one item
  acquisition call, and one recipe-unlock call.
- The content between the generated markers exactly matches
  `mods/Taste to Learn/patches/consume_hook.gml`.
- The exact vanilla anchor matched once.
- A deliberately bad-anchor fixture exited nonzero and restored `assets.zip` to the
  vanilla backup byte-for-byte, proving full archive rollback.
- `sandbox/config/mods/manifest.json` contains only Taste to Learn and its description.
- The sandbox backup remains vanilla with SHA-256
  `880795CC7994E7C17A571A3A6A55B917327DE93F242D9B7B68D5079E8B293449`.

The identical Taste to Learn hook had already passed a local gameplay test: consuming
Deviled Eggs marked the item acquired and unlocked its recipe. The fork installation
test confirms that exact hook is what the custom installer writes.

## Isolation guards

The following live files retained their pre-test hashes:

- Live `assets.zip`: `ECAC627D37B50117BDE34E8F40E88BB3A47E0DF9177E0A9E733AC097230B8A98`
- Live `assets.bak.zip`: `880795CC7994E7C17A571A3A6A55B917327DE93F242D9B7B68D5079E8B293449`
- Official MOMI executable: `D51F3F8E728D4A19F22C3D0E0DAC768FC8A188DFB3E601D0028A086A3F060A7D`
- Live AppData mod manifest: `E02B4C40735FE42C7D045A7E826078C3CB809370E1802FDD50F241657C03FAF1`

The final framework-dependent single-file GUI and CLI ran without producing a new
Windows Defender event. This packaging requires the .NET 8 Desktop Runtime already
installed on this machine.

## Release artifacts

See `packages/SHA256SUMS.txt` for the verified hashes of the binary, source, and
Taste to Learn ZIP packages.
