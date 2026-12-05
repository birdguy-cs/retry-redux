# RETRY Redux (`retry-redux`)

> Play Rovio's RETRY (2014) again on modern 64-bit Android phones, and on PC.

A port of RETRY to modern Unity, building on [re-RETRY](https://github.com/dancek/re-retry)'s patches.

RETRY was made with Unity 4.5, which could only build 32-bit Android apps. Many newer phones
(Pixel 7 and later, Fairphone 6, …) can't run 32-bit apps at all, so neither the original APK nor
[re-RETRY](https://github.com/dancek/re-retry)'s patched one will install on them.

This kit turns **your own copy** of the RETRY 1.5.0 APK into a Unity 2022.3 LTS project and builds
a **64-bit Android APK**, a **Linux** build and a **Windows** build from it.

**It contains no Rovio code or assets**, just like re-RETRY. Everything game-related comes out of
the APK you supply; see [What's in this kit](#whats-in-this-kit).

## Documentation

New here? Start with the **[Quick start](docs/quick-start.md)**. Everything else is in [`docs/`](docs/README.md):

- [Quick start](docs/quick-start.md): from nothing to the game on your phone or PC
- [Building](docs/building.md): targets, options, installing the APK, the PC versions
- [How it works](docs/how-it-works.md): every stage of the pipeline, in detail
- [What the port changes](docs/changes.md): every change, file by file, and why
- [Fidelity](docs/fidelity.md): how close it is to the original, and how that was checked
- [Source safety](docs/source-safety.md): why this repository contains no Rovio code, and how to verify it
- [Troubleshooting](docs/troubleshooting.md) · [FAQ](docs/faq.md) · [Maintainers](docs/maintainers.md)

## Quick start

```sh
./make-project.sh /path/to/RETRY-1.5.0.apk ~/retry-redux-project --build android,linux,windows
```

That one command does everything below, with no windows and no questions:

1. Checks the APK is the exact RETRY 1.5.0 release (SHA-256, the same file re-RETRY uses).
2. Downloads **AssetRipper 2.0.0** (pinned by checksum) and uses it to export the APK as a Unity project.
3. Puts the untouched export in a git repo.
4. Applies the port, see [What the port changes](#what-the-port-changes).
   Your APK also supplies the intro video and the original app icon.
5. **Reproducibility check:** compares all ~6500 files with `expected-project.sha256` and should print
   `IDENTICAL`.
6. **Upgrades the project to Unity 2022.3 for you,** headless (10–30 minutes the first time).
7. Builds whatever you asked for with `--build`. Results go in `~/retry-redux-project/Build/`:
   - `Android/retry-redux.apk`
   - `Linux/retry-redux.x86_64`
   - `Windows/retry-redux.exe`

To build again later (Unity runs in the background, no editor window):

```sh
./build.sh ~/retry-redux-project android          # or: linux, windows (several at once is fine)
```

### Requirements

- Linux x64 with `bash`, `curl`, `sha256sum`, `tar` (with xz), `unzip`, `git` and `python3`.
- **Unity 2022.3.62f3**, installed with Unity Hub, and signed in once in the Hub (a free Personal
  license is fine; Unity won't run, even in the background, without one).
  - For the APK: add **Android Build Support** (with OpenJDK and Android SDK & NDK) to that editor in the Hub.
  - For a Windows build: add **Windows Build Support (Mono)**.
- The Unity Hub Flatpak is detected and used automatically. Otherwise `~/Unity/Hub/Editor/2022.3.62f3/Editor`
  is used. Override with `UNITY_EDITOR=/path/to/Editor` and `UNITY_RUNNER=native|flatpak`.
- `AR_EXPORT=/path/to/export` reuses an existing AssetRipper 2.0.0 "Export Unity Project" folder (the one
  containing `ExportedProject/`) instead of running AssetRipper.

## About Unity's upgrade prompts

Opening a Unity 4 project in Unity 2022 normally brings up a series of alarming dialogs: "upgrade this
project?", "API Update Required: …make backups…", package changes, and so on. **The script answers all of
them for you in step 6, by running the same upgrade in Unity's headless mode.** It is the normal,
supported way to move a project to a newer Unity. Nothing outside the project folder is touched.

So when you open the finished project in Unity Hub (**Add → Add project from disk**), it opens straight
away with no upgrade prompts. You only need to open it if you want to; `build.sh` builds without it.
Inside the editor there's a **RETRY Redux** menu with the same builds.

The project's git history shows every stage separately: `git log` →
*untouched export* → *port applied* → *Unity 2022.3 upgrade*.

## What the port changes

The aim is that **the game plays exactly like the original.** Only these things differ:

**Needed to run on Unity 2022** (no change in behaviour):
- Unity 4 shortcuts (`x.renderer`, `.audio`, `.rigidbody2D`, `FindChild`, …) become their modern
  equivalents, in the game code and inside three bundled DLLs (`tools/DllFix.cs`).
- Code paths for components Unity has removed (GUITexture/GUIText, never used by RETRY) are dropped.
- The Unity 4 sprites in the export use a format Unity 2022 ignores. They are pointed at identical sprites
  that Unity makes from the same textures, and two built-in material/shader references are updated
  (`tools/fix_assets.py`).
- 10 shaders are re-implemented (`files/Assets/…/*.shader`). AssetRipper can't recover compiled shaders.
  Five are Unity 4.5's own built-in shader source, updated as Unity's upgrade guides describe. The other
  five are rewritten to do what the originals did (tint, scrolling backdrop, flight-path trail, …).
- 2D-physics options that didn't exist in Unity 4 are set to Unity 4's behaviour. Gravity, timestep and
  solver settings are the originals'.
  - Physics runs on Unity 2022's newer version of the Box2D engine. Collisions are computed the same way,
    but tiny numeric differences are possible.

**Dead online services removed** (their servers are gone):
- Rovio's Skynest SDK (32-bit-only native library): all 148 native calls are replaced with stubs.
- The game no longer waits at startup for Rovio's remote config server. It uses its built-in defaults, as
  the original does when the server can't be reached.
- Facebook's web loader, Flurry analytics and TestFlight are disabled.

**No ads, no telemetry:**
- Interstitials, banners and native ads are disabled. **"Watch an ad" rewards are granted immediately**
  (the free checkpoint in the in-game shop). This uses the same signals as a finished ad, so the game
  reacts exactly as it would after one.
- Unity's analytics, crash reporting, performance reporting and hardware statistics are all off. The
  Unity packages for ads, analytics and in-app purchases aren't included.
- **The Android build has no INTERNET permission**, so it can't send anything anywhere. (The game's
  only remaining file loads are local.)

**re-RETRY's patches**, re-done for this source:

| re-RETRY | here |
|---|---|
| 0001 change package and app name | `com.rovio.retry_mod`, "RETRY Redux" (`RetryPortBuild.cs`) |
| 0002 debuggable=true | `debuggable true` on the release build (`RetryPortBuild.cs`) |
| 0003 dummy Play Games client | `PlayGamesClientFactory` |
| 0004 unlock all levels | `StageManager.LoadUnlocks` |
| 0005 boss levels always open | `WorldMap` |
| 0006 worlds always unlockable | `WorldMap` |
| 0007 challenge retries not used up | `Statistics.ReduceStageTry` |
| 0008 coins not used up | `PlayerData.CoinsUsed` |

Patches 0004–0008 are switches in the game: **Settings → Mods** has *Unlock all*, *Free coins* and
*Free retries* (all **off** by default, so you get the original rules), plus *Delete save*, which wipes your
progress (on the next start) but keeps your settings.
See [What the port changes](docs/changes.md#mods-settings--mods).

**PC builds:** click or press **Space** to fly. The intro video plays through Unity's VideoPlayer (phones
use the system player, as before). Windowed 1280×720, resizable.

## What's in this kit

| | |
|---|---|
| `make-project.sh`, `build.sh`, `tools/unity.sh` | the scripts |
| `edits.json` | every change to the game's source, as **positions only**: for each file, the SHA-256 of the exported original and of the result, and a list of `[start, end, new text]` = "replace characters *start*–*end* with *new text*". Removed code is never stored, and there are no context lines. Every `new text` is written for the port (renamed API calls, `#if` guards, stub bodies, comments) |
| `tools/apply_edits.py` | applies `edits.json`; refuses any file whose checksum doesn't match, before or after |
| `tools/make_edits.py`, `tools/audit_edits.py` | maintainer tools: generate `edits.json`, and check that none of its inserted lines appear in the original source |
| `tools/fix_assets.py`, `tools/DllFix.cs` | reference and DLL fixes, described above |
| `files/` | new files: the build/settings script, the PC video and screenshot helpers, 10 shaders, the package list, the Unity version |
| `CHECKSUMS.sha256`, `expected-project.sha256` | checksums of the APK, AssetRipper and the expected result (checksums only, no content) |
| `docs/` | the full documentation |
| `LICENSE` | MIT, for this kit's own files (see its Scope section) |

## Not working / not included

- In-app purchases, leaderboards, friends, cloud saves and Facebook sharing. Their servers are long gone,
  Coins still come from playing (and from the reward buttons, which pay out instantly); for unlimited
  coins, turn on *Free coins* in Settings → Mods.
- Google Play Games is removed (as in re-RETRY).

## Credits

- **RETRY** © 2014 Rovio Entertainment.
- **[re-RETRY](https://github.com/dancek/re-retry)** by dancek: the original revival patches that RETRY
  Redux reimplements.
- **[AssetRipper](https://github.com/AssetRipper/AssetRipper)**: recovers the Unity project from the APK.
- **RETRY Redux** by [birdguy-cs](https://github.com/birdguy-cs), developed with
  [Claude](https://claude.com/claude-code) (Anthropic).

## License

The kit's own files are under the [MIT License](LICENSE); see its *Scope* section for what it doesn't cover.

## Legal

You need your own copy of RETRY 1.5.0. RETRY is © Rovio Entertainment. This kit contains none of its
code or assets.

re-RETRY's license condition for its patches is that you have spent at least $3.99 on in-app purchases in
Fail Plane (or, if that isn't available, in some other Rovio digital product). This kit reimplements those
patches, so consider it to apply here too.

Five shaders in `files/Assets/Shader` (`Unlit-*`, `Particle *`) are based on Unity Technologies' built-in
shader source for Unity 4.5.4, which Unity publishes for download. Later releases of that source are
MIT-licensed. AssetRipper (GPL-3.0) is downloaded by the script, not included.
