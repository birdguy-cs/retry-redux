# Troubleshooting

Each script stops at the first problem and names a log file. Unity's own logs are long: search them for
`error`, `[RetryPort]` or `Aborting`.

| Log | Written by |
|---|---|
| `<project>.work/assetripper.log` | stage 2, AssetRipper |
| `<project>.work/verify.log`, `project.sha256` | stage 5, the reproducibility check |
| `<project>.work/unity-upgrade.log` | stage 6, the Unity upgrade |
| `<project>/Logs/build-<target>.log` | `build.sh` |

## Before it starts

**`missing tool: …`**: install that program from your distribution (`python3`, `unzip`, `git`, …).

**`… already exists; pick another output dir or remove it`**: the script never overwrites. Choose a new
folder, or delete the old one (and its `.work` folder) yourself.

**`Unity 2022.3.62f3 not found at …`**: install that exact version with Unity Hub (see
[Quick start](quick-start.md#3-install-unity)), or point `UNITY_EDITOR` at its `Editor` folder.

## Stage 1: `APK checksum mismatch`

The file isn't the RETRY **1.5.0** release. Other versions, re-signed copies, re-RETRY's patched APK,
and XAPK/split bundles all fail. Check with `sha256sum` against `CHECKSUMS.sha256`.

## Stage 2: AssetRipper

- **`AssetRipper download checksum mismatch`**: the download was corrupted or intercepted. Delete
  `<project>.work/assetripper` and try again.
- **`AssetRipper did not start`**: another program may be using port 50873. Run with
  `AR_PORT=50999 ./make-project.sh …`. Also check `assetripper.log`.
- **`export incomplete`**: the export didn't produce a full project. It's usually disk space; check
  `assetripper.log`.
- If the headless mode gives you trouble, run AssetRipper's GUI yourself: **File → Open File** (the
  APK), then **Export → Export Unity Project**. Then run the script with
  `AR_EXPORT=/path/to/that/export/folder`. The folder you pass is the one that *contains*
  `ExportedProject/`.

## Stage 4: `source edits failed`

`apply_edits.py` found a file whose checksum doesn't match what the edits were made for. The export
differs from the expected one. Almost always this is a different AssetRipper version (when using
`AR_EXPORT`) or a different APK. Use AssetRipper **2.0.0**.

## Reproducibility check warning

`WARNING: differs from the reference project` lists the first differing files (`>` = your result,
`<` = expected). The script carries on, because the project may still be fine, but it is no longer the
tested one. Common causes:

- a different AssetRipper version or a re-used `AR_EXPORT` from another version (many files differ)
- a git setting that rewrites line endings (`core.autocrlf`). The script turns it off for its own
  commits, but a global attribute file can still interfere.
- a locally modified kit (for example after editing `files/`): see [Maintainers](maintainers.md)

## Stage 6: Unity upgrade fails

Look at the end of `<project>.work/unity-upgrade.log`.

- **License errors** (`No valid Unity Editor license found`, `Access token is unavailable`): open Unity
  Hub, sign in, and make sure a license is active (Hub → Preferences → Licenses). With the Flatpak Hub,
  the kit must run Unity through Flatpak too. That's automatic, or force it with `UNITY_RUNNER=flatpak`.
  `[Licensing::Module] Error: Access token is unavailable; failed to update` on its own is harmless if
  the upgrade continues.
- **`Scripts have compiler errors` / `error CS…`**: the edits didn't apply as expected (see
  stage 4), or a different Unity version is being used. It must be **2022.3.62f3**.
- **`Curl error 7: Failed to connect to … unity3d.com`** lines are harmless. They're the editor itself
  trying to reach Unity's services, not the game.

## Android build: `clang++: No such file or directory`

Unity Hub sometimes installs the Android NDK with broken internal shortcuts. For example `clang++` points
into a non-existent `…/NDK/android-ndk-r23b/` folder, so the compiler can't start. `build.sh` detects
this and uses an NDK r23b from your Android SDK instead, if there is one. To provide one:

- **Android Studio:** *Settings → Languages & Frameworks → Android SDK → SDK Tools*, tick *Show
  Package Details*, and install **NDK (Side by side) 23.1.7779620**. Or:
- **sdkmanager:** `sdkmanager "ndk;23.1.7779620"`. Or:
- **Any r23b folder:** `RETRY_ANDROID_NDK=/path/to/android-ndk-r23b ./build.sh …`

Reinstalling *Android Build Support* in Unity Hub may also fix it, or may reproduce the same broken
install.

## Android build: other failures

- **`Android SDK not found` / JDK errors**: install *Android Build Support* with its *OpenJDK* and
  *Android SDK & NDK Tools* sub-modules in Unity Hub.
- **Gradle errors**: look for `* What went wrong` in the build log. A first build needs internet
  access, to download Gradle's dependencies.

## Installing on the phone

- **`INSTALL_FAILED_UPDATE_INCOMPATIBLE`**: a re-RETRY install (same package name, different signing
  key) is in the way. Uninstall it first: `adb uninstall com.rovio.retry_mod`. That also deletes its
  progress.
- **`INSTALL_FAILED_NO_MATCHING_ABIS`**: the phone isn't ARM (very rare). RETRY Redux supports ARM64
  and ARMv7.
- **`adb: no devices`**: enable USB debugging, accept the "Allow USB debugging?" prompt on the phone,
  and check `adb devices`.

## PC builds

- **Linux: nothing happens / `Permission denied`**: `chmod +x retry-redux.x86_64`, and run it from
  inside its folder with the `_Data` folder next to it.
- **No window appears**: check `~/.config/unity3d/Rovio/RETRY Redux/Player.log`.
- **Windows SmartScreen warning**: the build is unsigned. Choose *More info → Run anyway*.
