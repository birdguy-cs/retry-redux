# How it works

```
your RETRY 1.5.0 APK
   │  1  checksum check
   │  2  AssetRipper 2.0.0 → Unity project (Unity 4.5 format)          ← commit 1: untouched export
   │  3  git init
   │  4  apply the port: edits.json, files/, fix_assets.py, DllFix    ← commit 2: port applied
   │  5  reproducibility check (every file's SHA-256)
   │  6  Unity 2022.3 headless upgrade + settings                     ← commit 3: Unity upgrade
   │  7  optional builds (build.sh)
   ▼
ready-to-use Unity 2022.3 project  →  APK / Linux / Windows builds
```

The kit is a recipe. The game itself only ever comes from the APK you supply.

## Background: why a port is needed

RETRY 1.5.0 was built with **Unity 4.5.4p1**. Its native libraries (`libunity.so`, `libmono.so`,
Rovio's `libSkynestSDK.so`) exist only as `armeabi-v7a` (32-bit ARM) and `x86`. Unity 4 never produced
64-bit Android builds. Many current phones have **no 32-bit support at all**: their CPUs (for example
Snapdragon 7s Gen 3, Tensor G3 and later) lack 32-bit ARM, and Android lists no 32-bit ABIs. Such a
phone refuses the APK (`INSTALL_FAILED_NO_MATCHING_ABIS`), whatever it's patched with.

Patching the APK can't fix this. The 32-bit engine itself would have to be replaced. So the game is
rebuilt with a modern Unity that produces 64-bit code. That needs a Unity *project*, which is what
AssetRipper recovers from the APK.

## Stage 1: checksum check

`sha256sum` of your APK must equal the `original.apk` line in `CHECKSUMS.sha256`. Every later stage
assumes exactly this input. `edits.json` records each file's expected checksum, and the reproducibility
check compares every output file, so a different APK version would fail later anyway.

## Stage 2: AssetRipper export

[AssetRipper](https://github.com/AssetRipper/AssetRipper) reads Unity games and writes them back out
as Unity projects: scenes, prefabs, textures, sounds, and C# source decompiled from the game's .NET
assemblies.

- The script downloads AssetRipper **2.0.0** (Linux x64) from its GitHub release and checks the
  archive's SHA-256 against `CHECKSUMS.sha256`.
- It runs AssetRipper headless (`--headless --port 50873`; change the port with `AR_PORT`) and drives
  its local web API: `POST /LoadFile` with the APK path, then `POST /Export/UnityProject` with the
  output folder.
- The export lands in `<output>.work/export/ExportedProject`. The script checks it contains
  `Assets/Init.unity`.

`AR_EXPORT=<folder>` skips the download and export and uses an existing "Export Unity Project" result
(the folder that contains `ExportedProject/`). That's useful if you run AssetRipper's GUI yourself.

The pinned AssetRipper version matters: another version decompiles slightly differently, and
`edits.json` would no longer match.

## Stage 3: the project and its git history

The export is copied to your output folder, a `.gitignore` for Unity's generated folders (`Library/`,
`Temp/`, `Logs/`, `Build/`, …) is written, and a git repository is created. **Commit 1 is the untouched
export.** Every later change is a separate commit, so in the finished project:

```sh
git log --oneline                 # the three stages
git diff HEAD~2 HEAD~1 --stat     # everything the port changed
git diff HEAD~1 HEAD --stat       # everything Unity's upgrade changed
```

## Stage 4: applying the port

In order:

1. **Two DLLs are deleted:** `System.Runtime.CompilerServices.Unsafe.dll` and
   `System.Runtime.InteropServices.dll`. AssetRipper adds them as polyfills, and they clash with Unity
   2022's own copies.
2. **`tools/apply_edits.py edits.json`** edits 128 C# files. Each file's SHA-256 must match the
   recorded original before editing and the recorded result after. If any file fails, nothing is
   written. The format is explained in [Source safety](source-safety.md); what the edits do is in
   [What the port changes](changes.md).
3. **`files/` is copied over the project.** This holds the build/settings script, the PC helpers,
   the shaders, the package list (`Packages/manifest.json`) and the Unity version
   (`ProjectSettings/ProjectVersion.txt`).
4. **Two files are copied out of your APK:** the intro video `assets/retry_intro.mp4` into
   `Assets/StreamingAssets/` (for PC builds), and the original app icon
   `res/drawable-xxxhdpi-v4/app_icon.png` (192×192) into `Assets/RetryPort/`. Its import settings
   (`files/…/app_icon.png.meta`) keep the pixel art exact: uncompressed, point filtering, no resizing.
5. **`tools/fix_assets.py`** fixes references that point at things Unity 2022 serves differently. It
   remaps about 7,000 built-in material/shader references and about 7,200 sprite references, and fixes
   one sprite pivot. See [What the port changes → Assets](changes.md#assets).
6. **`tools/DllFix.cs`** is compiled with Unity's own C# compiler and run against three bundled plugin
   DLLs: Vectrosity, P2D.Runtime and IFacebook. It uses Unity's copy of Mono.Cecil to rewrite calls to
   APIs that Unity removed.

Then commit 2.

## Stage 5: reproducibility check

`git ls-files` → `sha256sum` of every file in the project → compared with `expected-project.sha256`.
The right result is:

```
IDENTICAL to the reference project (6485 files)
```

The same APK, AssetRipper version and kit always give a byte-identical project. If anything differs,
the script lists the first differing files but carries on. See
[Troubleshooting](troubleshooting.md#reproducibility-check-warning).

`expected-project.sha256` contains only checksums and file names, no content.

## Stage 6: the Unity upgrade

This is the step that would otherwise mean opening the project in Unity and clicking through
"Upgrade?", "API Update Required", package dialogs and so on. The script runs:

```
Unity -batchmode -nographics -silent-crashes -projectPath <project> -accept-apiupdate \
      -executeMethod RetryPortCli.Setup -logFile <project>.work/unity-upgrade.log
```

- `-batchmode -nographics` means no window and no GPU needed.
- During start-up Unity imports every asset in the 2022.3 format: textures, sprites, audio, scenes
  and prefabs.
- `-accept-apiupdate` runs Unity's script/DLL **API updater**, which the editor would otherwise ask
  about.
- Because `ProjectVersion.txt` already says 2022.3.62f3 and `Packages/manifest.json` lists the
  packages, Unity has no version or package questions to ask.
- `RetryPortCli.Setup` then applies and saves the port's settings (see
  [Building → What a build sets](building.md#what-a-build-sets)) and exits.

The first import takes 10–30 minutes. The script checks the log for the `[RetryPort] Settings applied`
line, then makes commit 3. Afterwards, opening the project in Unity Hub shows no prompts.

**Nothing outside the project folder is changed.** Unity keeps its import cache in the project's
`Library/` folder.

## Stage 7: builds

`--build android,linux,windows` calls `build.sh` for each target (see [Building](building.md)). You can
also skip it and run `build.sh` later.

## Files the script leaves behind

- `<output>/`: the project, a normal Unity 2022.3 project in git
- `<output>.work/`: scratch files (AssetRipper download and export, DllFix build, logs, the checksum
  list). Delete it once you're happy.
