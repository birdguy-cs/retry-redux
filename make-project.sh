#!/usr/bin/env bash
# RETRY Redux: turn your own copy of RETRY 1.5.0 (Android APK) into a ready-to-use Unity 2022.3 project
# that builds a 64-bit Android APK and PC versions. The kit contains no Rovio code or assets: everything
# comes from the APK you supply. Unity's project upgrade is done here, headless, so opening the project
# later shows no upgrade prompts.
#
# usage: ./make-project.sh <RETRY-1.5.0.apk> [output-dir] [--build android,linux,windows]
#
# env:   UNITY_EDITOR  Unity 2022.3.62f3 "Editor" folder (default: ~/Unity/Hub/Editor/2022.3.62f3/Editor)
#        UNITY_RUNNER  native | flatpak (default: auto)
#        AR_PORT       local port for AssetRipper (default 50873)
#        AR_EXPORT     reuse an existing AssetRipper 2.0.0 "Export Unity Project" folder (the one
#                      containing ExportedProject/) instead of running AssetRipper
set -euo pipefail

KIT="$(cd "$(dirname "$0")" && pwd)"
. "$KIT/tools/unity.sh"
BUILD=""; POS=()
while [ $# -gt 0 ]; do
  case "$1" in
    --build) BUILD="${2:?--build needs targets, e.g. --build android,linux}"; shift 2;;
    --build=*) BUILD="${1#--build=}"; shift;;
    *) POS+=("$1"); shift;;
  esac
done
APK="$(realpath "${POS[0]:?usage: $0 <RETRY-1.5.0.apk> [output-dir] [--build android,linux,windows]}")"
OUT="$(realpath -m "${POS[1]:-$PWD/RetryPort}")"
AR_PORT="${AR_PORT:-50873}"
AR_VERSION=2.0.0
AR_URL="https://github.com/AssetRipper/AssetRipper/releases/download/$AR_VERSION/AssetRipper_linux_x64.tar.xz"
WORK="$OUT.work"
GIT=(git -c user.name=retry-redux -c user.email=retry-redux@localhost -c core.autocrlf=false)

step() { printf '\n==> %s\n' "$*"; }
die()  { printf 'ERROR: %s\n' "$*" >&2; exit 1; }

for t in curl sha256sum tar unzip git python3; do command -v "$t" >/dev/null || die "missing tool: $t"; done
[ -e "$OUT" ] && die "$OUT already exists; pick another output dir or remove it"
unity_check || exit 1
DATA="$UNITY_EDITOR/Data"

step "1/7 Checking the APK is RETRY 1.5.0"
[ "$(sha256sum "$APK" | cut -d' ' -f1)" = "$(awk '/original.apk/{print $1}' "$KIT/CHECKSUMS.sha256")" ] \
  || die "APK checksum mismatch: this kit needs the exact RETRY 1.5.0 APK (see README)"

mkdir -p "$WORK"
if [ -n "${AR_EXPORT:-}" ]; then
  step "2/7 Using existing AssetRipper export: $AR_EXPORT"
  EXPORT="$(realpath "$AR_EXPORT")"
else
  step "2/7 Exporting the APK with AssetRipper $AR_VERSION (headless, a few minutes)"
  AR="$WORK/assetripper"
  if [ ! -x "$AR/AssetRipper.GUI.Free" ]; then
    mkdir -p "$AR"
    curl -fL --retry 3 -o "$AR/ar.tar.xz" "$AR_URL"
    [ "$(sha256sum "$AR/ar.tar.xz" | cut -d' ' -f1)" = "$(awk '/AssetRipper_linux_x64.tar.xz/{print $1}' "$KIT/CHECKSUMS.sha256")" ] \
      || die "AssetRipper download checksum mismatch"
    tar -xJf "$AR/ar.tar.xz" -C "$AR"
  fi
  EXPORT="$WORK/export"; rm -rf "$EXPORT"; mkdir -p "$EXPORT"
  "$AR/AssetRipper.GUI.Free" --headless --port "$AR_PORT" >"$WORK/assetripper.log" 2>&1 &
  AR_PID=$!
  trap 'kill $AR_PID 2>/dev/null || true' EXIT
  for _ in $(seq 1 120); do curl -sf "http://127.0.0.1:$AR_PORT/" >/dev/null && break; sleep 1; done
  curl -sf "http://127.0.0.1:$AR_PORT/" >/dev/null || die "AssetRipper did not start (see $WORK/assetripper.log)"
  curl -sf -o /dev/null -X POST --data-urlencode "Path=$APK" "http://127.0.0.1:$AR_PORT/LoadFile" || die "AssetRipper failed to load the APK"
  curl -sf -o /dev/null -X POST --data-urlencode "Path=$EXPORT" --data "CreateSubfolder=false" "http://127.0.0.1:$AR_PORT/Export/UnityProject" \
    || die "AssetRipper export failed"
  kill $AR_PID 2>/dev/null || true; trap - EXIT
fi
[ -f "$EXPORT/ExportedProject/Assets/Init.unity" ] || die "export incomplete (no Assets/Init.unity)"

step "3/7 Creating the project (git-tracked; first commit = untouched export)"
cp -a "$EXPORT/ExportedProject" "$OUT"
cd "$OUT"
printf 'Library/\nTemp/\nLogs/\nobj/\nBuild/\nUserSettings/\n*.csproj\n*.sln\n' > .gitignore
"${GIT[@]}" init -q && "${GIT[@]}" add -A && "${GIT[@]}" commit -qm "AssetRipper $AR_VERSION export of RETRY 1.5.0 (untouched)"

step "4/7 Applying the port"
# AssetRipper's polyfill DLLs clash with Unity 2022's own copies
rm -f Assets/Plugins/System.Runtime.CompilerServices.Unsafe.dll{,.meta} Assets/Plugins/System.Runtime.InteropServices.dll{,.meta}
python3 -I "$KIT/tools/apply_edits.py" "$OUT" "$KIT/edits.json" || die "source edits failed (export differs from the expected one?)"
cp -a "$KIT/files/." "$OUT/"                  # files written for the port (build script, shaders, settings)
unzip -q -j -o "$APK" assets/retry_intro.mp4 -d Assets/StreamingAssets   # intro video, for PC builds
unzip -q -j -o "$APK" res/drawable-xxxhdpi-v4/app_icon.png -d Assets/RetryPort   # the original app icon (192x192)
python3 -I "$KIT/tools/fix_assets.py" "$OUT"
# Unity-4-only calls inside bundled plugin DLLs (Vectrosity, P2D, Facebook)
T="$WORK/dllfix"; mkdir -p "$T"
RT=$(ls -d "$DATA"/NetCoreRuntime/shared/Microsoft.NETCore.App/* | head -1)
REFS=(); for f in System.Runtime System.Console System.Collections System.Linq System.Private.CoreLib netstandard mscorlib; do REFS+=("-r:$RT/$f.dll"); done
"$DATA/NetCoreRuntime/dotnet" "$DATA/DotNetSdkRoslyn/csc.dll" -nologo -noconfig -nostdlib -nowarn:1701,1702 "${REFS[@]}" \
  -r:"$DATA/Managed/Unity.Cecil.dll" -out:"$T/DllFix.dll" "$KIT/tools/DllFix.cs" >/dev/null
cp "$DATA/Managed/Unity.Cecil.dll" "$T/"
printf '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$T/DllFix.runtimeconfig.json"
for d in Vectrosity P2D.Runtime IFacebook; do
  "$DATA/NetCoreRuntime/dotnet" "$T/DllFix.dll" fix "$DATA/Managed" "Assets/Plugins/$d.dll" "$T/$d.dll" >/dev/null
  cp "$T/$d.dll" "Assets/Plugins/$d.dll"
done
"${GIT[@]}" add -A && "${GIT[@]}" commit -qm "RETRY Redux port applied"

step "5/7 Reproducibility check"
git ls-files -z | xargs -0 sha256sum | sort -k2 > "$WORK/project.sha256"
if cmp -s "$WORK/project.sha256" "$KIT/expected-project.sha256"; then
  echo "    IDENTICAL to the reference project ($(wc -l < "$KIT/expected-project.sha256") files)"
else
  echo "    WARNING: differs from the reference project:"
  diff "$KIT/expected-project.sha256" "$WORK/project.sha256" | grep '^[<>]' | head -10 | sed 's/^/      /'
fi

[ -n "${RR_STOP_AFTER_CHECK:-}" ] && { echo "(stopping before the Unity step: RR_STOP_AFTER_CHECK)"; exit 0; }

step "6/7 Upgrading the project to Unity $UNITY_VERSION (headless; first import takes 10-30 minutes)"
# This is what Unity would otherwise ask about when you open the project: importing every asset in the
# new format, running Unity's script/DLL API updater, and storing the port's settings. Doing it here
# means opening the project later shows no prompts.
LOG="$WORK/unity-upgrade.log"
unity_run "$LOG" -projectPath "$OUT" -accept-apiupdate -executeMethod RetryPortCli.Setup \
  && grep -q '\[RetryPort\] Settings applied' "$LOG" \
  || { grep -E 'error CS|Aborting|license|License' "$LOG" | head -20 >&2; die "Unity upgrade failed; see $LOG"; }
"${GIT[@]}" add -A && "${GIT[@]}" commit -qm "Unity $UNITY_VERSION upgrade (automatic, headless)"
echo "    done"

step "7/7 Builds"
if [ -n "$BUILD" ]; then
  "$KIT/build.sh" "$OUT" ${BUILD//,/ }
else
  echo "    none requested (use --build android,linux,windows, or run build.sh later)"
fi

cat <<EOF

Done: $OUT
Build any time, no editor window needed:
    $KIT/build.sh "$OUT" android        -> Build/Android/retry-redux.apk
    $KIT/build.sh "$OUT" linux windows  -> Build/Linux/retry-redux.x86_64, Build/Windows/retry-redux.exe
Or open it in Unity Hub (Add > Add project from disk; editor $UNITY_VERSION) and use the "RETRY Redux" menu.
'git log' in the project shows each stage: untouched export -> port -> Unity upgrade.
(Scratch files are in $WORK; delete it when you're happy.)
EOF
