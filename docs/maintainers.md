# Maintainers: changing the port

How to change the game or the kit and regenerate the kit's data so it stays reproducible and free of
Rovio code.

## Repository layout

```
make-project.sh            APK → ready project (7 stages, see how-it-works.md)
build.sh                   project → builds (headless)
tools/unity.sh             finds and runs Unity headless (native or Flatpak); sourced by both scripts
tools/apply_edits.py       applies edits.json (checks SHA-256 before and after)
tools/make_edits.py        maintainer: generates edits.json from export + modified project
tools/audit_edits.py       maintainer: checks inserted text against the original source
tools/fix_assets.py        built-in reference remap + sprite retarget + pivot fix
tools/DllFix.cs            Cecil tool: rewrites removed Unity 4 calls in plugin DLLs (modes: scan, fix, refs)
edits.json                 position-only source edits (see source-safety.md)
files/                     new files copied over the project (with their .meta files)
CHECKSUMS.sha256           APK + AssetRipper archive checksums
expected-project.sha256    checksum of every file the pipeline produces before the Unity upgrade
docs/                      this documentation
```

## Pinned versions

| Thing | Version | Where it's pinned |
|---|---|---|
| RETRY APK | 1.5.0 (version code 11) | `CHECKSUMS.sha256` |
| AssetRipper | 2.0.0 (linux_x64) | `make-project.sh` (`AR_VERSION`) + `CHECKSUMS.sha256` |
| Unity | 2022.3.62f3 | `tools/unity.sh` (`UNITY_VERSION`), `files/ProjectSettings/ProjectVersion.txt` |
| Android NDK | r23b (23.1.7779620) | required by Unity 2022.3; `build.sh` |

Changing any of these means regenerating `edits.json` and `expected-project.sha256`, and re-testing.

## Workflow for a change

1. **Make a project and work in it.** Stop before the Unity upgrade if you want a clean base:

   ```sh
   RR_STOP_AFTER_CHECK=1 ./make-project.sh RETRY-1.5.0.apk ~/rr-dev
   ```

   Or use a full project. The `.cs` files are identical either way, because the Unity upgrade doesn't
   change game source (`git diff HEAD~1 HEAD -- '*.cs'` is empty after stage 6).

2. **Edit the C#** in Unity or any editor. Conventions:
   - Mark every change with a `// port: …` comment. Name re-RETRY patches as `// port (re-RETRY 000N): …`.
   - Prefer the smallest possible change: change a condition, don't rewrite a method. Less inserted text
     means less to audit.
   - Keep behaviour identical unless the change is meant to differ. If it's meant to, add it to
     [What the port changes](changes.md).

3. **New files** (new scripts, shaders) go in `files/` at the same path, **with their `.meta` files**.
   Unity generates those on first import. Keeping them gives the files stable GUIDs, so scenes can
   reference them and the pipeline stays reproducible. Write new files from scratch; never copy
   decompiled code into them.

4. **Compile-check** by opening the project, or headless:

   ```sh
   UNITY_EDITOR=… ./build.sh ~/rr-dev linux     # fastest full check: compiles and builds
   ```

5. **Regenerate `edits.json`** from the untouched export (commit 1 of the dev project) and your result:

   ```sh
   cd ~/rr-dev
   git worktree add /tmp/rr-export "$(git rev-list --max-parents=0 HEAD)"   # untouched export
   git diff --name-only "$(git rev-list --max-parents=0 HEAD)" -- '*.cs' \
     | while read f; do [ -f "/tmp/rr-export/$f" ] && echo "$f"; done > /tmp/edited.txt
   tr '\n' '\0' < /tmp/edited.txt | xargs -0 python3 /path/to/retry-redux/tools/make_edits.py \
     /tmp/rr-export . /path/to/retry-redux/edits.json
   git worktree remove /tmp/rr-export
   ```

   `make_edits.py <original-root> <modified-root> <out.json> <relative paths…>` prints the number of files,
   edits and inserted characters. Only `.cs` files that exist in the export go in `edits.json`. New
   files go in `files/`.

6. **Audit:**

   ```sh
   python3 tools/audit_edits.py edits.json /tmp/rr-export/Assets     # (before removing the worktree)
   ```

   Every flagged line must be something you wrote, not code moved from the original. Large inserts are
   listed; read them.

7. **Regenerate the reference checksums** with a fresh pipeline run, then confirm a second run matches:

   ```sh
   RR_STOP_AFTER_CHECK=1 AR_EXPORT=/path/to/export ./make-project.sh RETRY-1.5.0.apk /tmp/rr-a
   cp /tmp/rr-a.work/project.sha256 expected-project.sha256
   RR_STOP_AFTER_CHECK=1 AR_EXPORT=/path/to/export ./make-project.sh RETRY-1.5.0.apk /tmp/rr-b   # → IDENTICAL
   ```

8. **Test:** a full run (with the Unity upgrade), Linux and Android builds, the
   [screenshot tour](building.md#developer-screenshot-tour), and the game on a phone.

## Asset and DLL fixes

- **`fix_assets.py`** works on text (YAML) assets by regex. It only rewrites references
  (`{fileID: …, guid: …, type: …}`) and one texture importer pivot. Add new reference fixes there, and
  explain them in its docstring and in [changes.md](changes.md#assets).
- **`DllFix.cs`**: `scan <Managed dir> <dll>` lists calls to members missing from Unity 2022;
  `fix <Managed dir> <in.dll> <out.dll>` rewrites the known ones (component shortcuts →
  `GetComponent<T>()`, `isWebPlayer` → `false`); `refs <Managed dir> <dll>` dumps all member references.
  The `Managed` directory is the editor's `Data/Managed`. Renames that Unity's own API updater knows
  (`center`→`offset`, `hdr`→`allowHDR`) are left to stage 6.

## Debugging rendering

PC builds accept `-retryport-shots <dir>` (see [Building](building.md#developer-screenshot-tour)). Next
to each PNG it writes `*.renderers.tsv`: camera, object path, on-screen rectangle, material/shader,
sprite, world position and scale of every visible renderer. Compare two runs' PNGs to find regressions,
and use the TSV to find which object is drawn wrong.

Run it with `-batchmode` so it stays off-screen and silent (`AudioListener` is muted while it runs).
