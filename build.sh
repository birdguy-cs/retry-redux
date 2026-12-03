#!/usr/bin/env bash
# RETRY Redux: build the game from a project made by make-project.sh. Headless: Unity runs in the
# background with no window. You never need to open the editor (you still can, any time).
#
# usage: ./build.sh <project-dir> <target>...    targets: android  linux  windows
# env:   RETRY_ANDROID_NDK  Android NDK r23b folder to use (default: Unity's, or ~/Android/Sdk/ndk/23.1.7779620
#                           when Unity's copy is broken)
# output: <project-dir>/Build/Android/retry-redux.apk, Build/Linux/retry-redux.x86_64, Build/Windows/retry-redux.exe
set -euo pipefail
KIT="$(cd "$(dirname "$0")" && pwd)"
. "$KIT/tools/unity.sh"
PROJ="$(realpath "${1:?usage: $0 <project-dir> android|linux|windows ...}")"; shift
[ $# -gt 0 ] || { echo "usage: $0 <project-dir> android|linux|windows ..." >&2; exit 1; }
[ -f "$PROJ/Assets/Editor/RetryPortBuild.cs" ] || { echo "ERROR: $PROJ is not a RETRY Redux project" >&2; exit 1; }
unity_check
mkdir -p "$PROJ/Logs"

# Android NDK: Unity 2022.3 needs r23b. Use RETRY_ANDROID_NDK if set; otherwise Unity's own copy, unless its
# compiler can't run (Unity Hub sometimes installs it with broken links), then an r23b in the Android SDK.
NDK_ARGS=()
if [ -n "${RETRY_ANDROID_NDK:-}" ]; then
  NDK_ARGS=(-retryNdk "$RETRY_ANDROID_NDK")
elif ! "$UNITY_EDITOR/Data/PlaybackEngines/AndroidPlayer/NDK/toolchains/llvm/prebuilt/linux-x86_64/bin/clang++" --version >/dev/null 2>&1; then
  for d in "${ANDROID_HOME:-}" "${ANDROID_SDK_ROOT:-}" "$HOME/Android/Sdk"; do
    [ -n "$d" ] && [ -x "$d/ndk/23.1.7779620/toolchains/llvm/prebuilt/linux-x86_64/bin/clang++" ] && { NDK_ARGS=(-retryNdk "$d/ndk/23.1.7779620"); break; }
  done
fi
for t in "$@"; do
  case "$t" in android|linux|windows) ;; *) echo "ERROR: unknown target '$t' (android, linux or windows)" >&2; exit 1;; esac
  echo "==> Building $t (several minutes; Android/IL2CPP can take 20+ the first time)"
  log="$PROJ/Logs/build-$t.log"
  extra=()
  if [ "$t" = android ]; then
    if [ ${#NDK_ARGS[@]} -gt 0 ]; then echo "    using Android NDK ${NDK_ARGS[1]}"; extra=("${NDK_ARGS[@]}")
    elif ! "$UNITY_EDITOR/Data/PlaybackEngines/AndroidPlayer/NDK/toolchains/llvm/prebuilt/linux-x86_64/bin/clang++" --version >/dev/null 2>&1; then
      echo "ERROR: Unity's Android NDK can't run and no NDK r23b was found. Install 'NDK (Side by side) 23.1.7779620'" >&2
      echo "       in Android Studio's SDK Manager, or set RETRY_ANDROID_NDK=/path/to/android-ndk-r23b" >&2; exit 1
    fi
  fi
  if unity_run "$log" -projectPath "$PROJ" -executeMethod RetryPortCli.Build -retryTarget "$t" "${extra[@]}" \
     && grep -q '\[RetryPort\] Build result: Succeeded' "$log"; then
    grep -o '\[RetryPort\] Build result: Succeeded -> .*' "$log" | sed 's/^\[RetryPort\] Build result: Succeeded ->/    OK:/'
  else
    echo "    FAILED: see $log" >&2
    grep -E 'error CS|Build Failed|BuildFailedException|\[RetryPort\]' "$log" | head -20 >&2 || true
    exit 1
  fi
done
