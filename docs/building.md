# Building

Once `make-project.sh` has made a project, `build.sh` builds the game from it as often as you like:

```sh
./build.sh <project-dir> <target>...
./build.sh ~/retry-redux-project android
./build.sh ~/retry-redux-project linux windows
```

Unity runs **headless**: no window, no sound, nothing to click. Each build writes a full Unity log to
`<project-dir>/Logs/build-<target>.log`. A successful build prints `OK: <path>`. A failed build prints
the relevant error lines and exits with a non-zero status.

## Targets

| Target | Output | Scripting | Needs |
|---|---|---|---|
| `android` | `Build/Android/retry-redux.apk` (about 60 MB) | IL2CPP, ARM64 + ARMv7 | Android Build Support |
| `linux` | `Build/Linux/retry-redux.x86_64` (+ `_Data/`, `UnityPlayer.so`) | Mono | nothing extra |
| `windows` | `Build/Windows/retry-redux.exe` (+ `_Data/`, DLLs) | Mono | Windows Build Support (Mono) |

The first Android build is the slowest, roughly 5–25 minutes depending on the PC: IL2CPP converts all
game code to C++ and compiles it for two CPU architectures. Later builds reuse most of that work.
PC builds take a few minutes.

The PC outputs are folders. Copy the whole `Build/Linux` or `Build/Windows` folder, not just the
executable.

## Options (environment variables)

| Variable | Default | Meaning |
|---|---|---|
| `UNITY_EDITOR` | `~/Unity/Hub/Editor/2022.3.62f3/Editor` | the Unity editor's `Editor` folder |
| `UNITY_RUNNER` | `flatpak` if Unity Hub is installed as the Flatpak `com.unity.UnityHub`, else `native` | how Unity is started |
| `RETRY_ANDROID_NDK` | Unity's own NDK | an Android NDK **r23b** folder to use instead (see below) |

Why the Flatpak runner exists: the Flatpak Unity Hub stores your Unity license inside its sandbox. An
editor started outside the sandbox can't see it and refuses to run. The kit then starts the editor
through `flatpak run --command=…/Unity com.unity.UnityHub`, which is exactly what the Hub does.

### Android NDK

Unity 2022.3 compiles Android code with the NDK version it was made for, **r23b** (23.1.7779620).
`build.sh` picks one as follows:

1. `RETRY_ANDROID_NDK`, if set.
2. Unity's own NDK (installed with *Android Build Support*), if its compiler runs.
3. Otherwise `$ANDROID_HOME`, `$ANDROID_SDK_ROOT` or `~/Android/Sdk` → `ndk/23.1.7779620`, if present.

Step 3 exists because Unity Hub sometimes installs its NDK with broken internal links, so its compiler
can't start (see [Troubleshooting](troubleshooting.md#android-build-clang-no-such-file-or-directory)).
Unity's NDK setting is changed only for the duration of that build and restored afterwards.

## Building from inside the Unity editor

You never need the editor, but you can use it: Unity Hub → **Add** → **Add project from disk** → pick
the project folder. The project is already upgraded, so it opens straight away with no prompts. The
**RETRY Redux** menu has:

- **Apply Settings**: writes the port's player settings (also done automatically by every build)
- **Build APK (Android)**, **Build Linux (PC)**, **Build Windows (PC)**: the same builds as `build.sh`,
  with the same output paths

## What a build sets

Every build first runs `RetryPortBuild.ApplySettings()` (`Assets/Editor/RetryPortBuild.cs`). These
settings are applied every time, so they can't drift:

- **Identity:** product name "RETRY Redux", company "Rovio" (as in the original), version 1.5.0 / code 11,
  package `com.rovio.retry_mod`.
- **Icon:** RETRY's original app icon (from your APK), as the Android launcher icon (legacy and round,
  as the original had) and as the PC window/executable icon.
- **Android:** IL2CPP, ARM64 + ARMv7, minimum Android 6.0 (API 23), landscape only, default graphics
  APIs. A post-build step marks the APK `debuggable` (as re-RETRY does) and **removes the INTERNET
  permission**.
- **PC:** Mono, windowed 1280×720, resizable.
- **No telemetry:** Unity hardware statistics, analytics, crash reporting and performance reporting
  are all off.
- **Physics:** 2D-physics options that didn't exist in Unity 4 are set to Unity 4's behaviour (see
  [Fidelity](fidelity.md)).

## Installing on a phone

The APK is signed with Unity's debug key, so Android treats it like any other sideloaded app.

- **With a PC (adb):** enable USB debugging, connect the phone, `adb install retry-redux.apk`. To
  update an existing install, use `adb install -r retry-redux.apk`; your progress is kept.
- **Without a PC:** copy the APK to the phone, open it in a file manager and allow "install unknown
  apps" for that file manager when asked.

The package name `com.rovio.retry_mod` is the same one re-RETRY uses. It's different from the original
`com.rovio.retry`, so both can be installed at once. A re-RETRY install would be *replaced*, but because
the two are signed with different keys Android asks you to uninstall it first.

Requirements: Android 6.0 or newer. ARM64 phones run the 64-bit code. Older 32-bit ARM phones run the
included ARMv7 code.

## Running the PC versions

- **Linux:** `./retry-redux.x86_64` from inside `Build/Linux`. Make sure it's executable
  (`chmod +x`).
- **Windows:** `retry-redux.exe` from inside `Build/Windows`. Windows SmartScreen may warn about an
  unsigned program; choose *More info → Run anyway*.
- **Controls:** left mouse button or **Space** = the phone's tap (throttle). Menus use the mouse.
- **Saves** go in Unity's standard player-prefs location:
  - Linux: `~/.config/unity3d/Rovio/RETRY Redux/`
  - Windows: the registry under `HKCU\Software\Rovio\RETRY Redux`

### Developer screenshot tour

PC builds accept `-retryport-shots <dir>`. Combined with `-batchmode`, the game runs muted and
off-screen, visits the menus and a sample of stages, and writes PNG screenshots plus a list of every
visible renderer's on-screen rectangle (`*.renderers.tsv`). It's useful for spotting visual regressions
without watching the game:

```sh
./retry-redux.x86_64 -batchmode -logFile shots/player.log -retryport-shots shots
```

The tour also opens **Settings → Mods**, flips *Unlock all* and arms (doesn't confirm) *Delete save*.
Add `-retryport-unlock-test` to test *Unlock all* instead: it shoots both world maps, switches the mod while the
game runs, shoots them again, switches it back and shoots again (compare with a fresh start). Add
`-retryport-delete-save` to confirm the deletion instead: the game shows "SAVE DELETED" and closes,
and the next start wipes the save. **This deletes that copy's progress**, so use it on a test install only.

Without `-retryport-shots` the helper does nothing.
