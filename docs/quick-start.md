# Quick start

This takes you from nothing to RETRY Redux running on your phone or PC. Expect about an hour,
most of it waiting for downloads and Unity.

## 1. What you need

- **A Linux x64 PC** with `bash`, `curl`, `sha256sum`, `tar` (with xz support), `unzip`, `git` and
  `python3`. Most distributions have all of these already.
- **About 15 GB of free disk space**: Unity ~6 GB, Android support ~4 GB, the generated project and
  its cache ~4 GB.
- **Your own copy of RETRY 1.5.0 for Android** (see step 2).
- **Unity Hub and Unity 2022.3.62f3** (see step 3). A free Unity account is enough.

## 2. Get your RETRY APK

The kit needs the exact RETRY **1.5.0** APK (`com.rovio.retry`, version code 11). It checks the file's
SHA-256 against [`CHECKSUMS.sha256`](../CHECKSUMS.sha256) and refuses anything else. This is the same
file [re-RETRY](https://github.com/dancek/re-retry) uses.

If RETRY is still installed on an old phone, you can copy it off with `adb`:

```sh
adb shell pm path com.rovio.retry          # prints package:/data/app/…/base.apk
adb pull /data/app/…/base.apk RETRY-1.5.0.apk
sha256sum RETRY-1.5.0.apk                  # compare with CHECKSUMS.sha256
```

## 3. Install Unity

1. Install **Unity Hub**, either from [unity.com](https://unity.com/download) or as the Flatpak
   `com.unity.UnityHub`. Both work; the kit detects the Flatpak automatically.
2. Sign in to Unity Hub with your Unity account. A free **Personal** license is fine. Unity refuses to
   start without an active license, even when the kit runs it in the background.
3. In Unity Hub → **Installs** → **Install Editor**, pick **2022.3.62f3**. It's under "Archive" if it
   isn't listed. Add these modules:
   - **Android Build Support**, including *OpenJDK* and *Android SDK & NDK Tools*, for the phone build.
   - **Windows Build Support (Mono)**, only if you want a Windows build.
   - Linux builds need nothing extra.

The default install location is `~/Unity/Hub/Editor/2022.3.62f3`. If yours is elsewhere, set
`UNITY_EDITOR=/path/to/2022.3.62f3/Editor` for the commands below.

## 4. Make the project and build

```sh
git clone https://github.com/birdguy-cs/retry-redux.git
cd retry-redux
./make-project.sh /path/to/RETRY-1.5.0.apk ~/retry-redux-project --build android,linux
```

You can leave it running. It prints each of its 7 stages (details in [How it works](how-it-works.md)):

```
==> 1/7 Checking the APK is RETRY 1.5.0
==> 2/7 Exporting the APK with AssetRipper 2.0.0 (headless, a few minutes)
==> 3/7 Creating the project (git-tracked; first commit = untouched export)
==> 4/7 Applying the port
==> 5/7 Reproducibility check
    IDENTICAL to the reference project (6485 files)
==> 6/7 Upgrading the project to Unity 2022.3.62f3 (headless; first import takes 10-30 minutes)
==> 7/7 Builds
```

No Unity window opens and nothing asks you anything. When it finishes, the results are in
`~/retry-redux-project/Build/`.

## 5. Play

**Phone**: turn on USB debugging (Settings → About phone → tap *Build number* 7 times, then
Developer options → USB debugging), connect the phone, and run:

```sh
adb install ~/retry-redux-project/Build/Android/retry-redux.apk
```

It installs as **RETRY Redux** next to the original game, if you still have it. See [Building →
Installing on a phone](building.md#installing-on-a-phone) for other ways.

**PC**: run `~/retry-redux-project/Build/Linux/retry-redux.x86_64`. Click or press **Space** to fly.

If any step fails, see [Troubleshooting](troubleshooting.md).
