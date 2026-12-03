#!/usr/bin/env bash
# re-RETRY-64: build the game from a project made by make-project.sh. Headless: Unity runs in the
# background with no window. You never need to open the editor (you still can, any time).
#
# usage: ./build.sh <project-dir> <target>...    targets: android  linux  windows
# output: <project-dir>/Build/Android/re-RETRY-arm64.apk, Build/Linux/re-RETRY.x86_64, Build/Windows/re-RETRY.exe
set -euo pipefail
KIT="$(cd "$(dirname "$0")" && pwd)"
. "$KIT/tools/unity.sh"
PROJ="$(realpath "${1:?usage: $0 <project-dir> android|linux|windows ...}")"; shift
[ $# -gt 0 ] || { echo "usage: $0 <project-dir> android|linux|windows ..." >&2; exit 1; }
[ -f "$PROJ/Assets/Editor/RetryPortBuild.cs" ] || { echo "ERROR: $PROJ is not a re-RETRY-64 project" >&2; exit 1; }
unity_check
mkdir -p "$PROJ/Logs"
for t in "$@"; do
  case "$t" in android|linux|windows) ;; *) echo "ERROR: unknown target '$t' (android, linux or windows)" >&2; exit 1;; esac
  echo "==> Building $t (several minutes; Android/IL2CPP can take 20+ the first time)"
  log="$PROJ/Logs/build-$t.log"
  if unity_run "$log" -projectPath "$PROJ" -executeMethod RetryPortCli.Build -retryTarget "$t" \
     && grep -q '\[RetryPort\] Build result: Succeeded' "$log"; then
    grep -o '\[RetryPort\] Build result: Succeeded -> .*' "$log" | sed 's/^\[RetryPort\] Build result: Succeeded ->/    OK:/'
  else
    echo "    FAILED: see $log" >&2
    grep -E 'error CS|Build Failed|BuildFailedException|\[RetryPort\]' "$log" | head -20 >&2 || true
    exit 1
  fi
done
