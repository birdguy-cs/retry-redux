# Sourced by make-project.sh and build.sh: run Unity 2022.3.62f3 headless (no window, no sound).
#
# env: UNITY_EDITOR  the editor's "Editor" folder (default ~/Unity/Hub/Editor/2022.3.62f3/Editor)
#      UNITY_RUNNER  native | flatpak (default: flatpak if Unity Hub is installed as a Flatpak,
#                    because the Flatpak Hub keeps the Unity license inside its sandbox)
UNITY_VERSION=2022.3.62f3
UNITY_EDITOR="${UNITY_EDITOR:-$HOME/Unity/Hub/Editor/$UNITY_VERSION/Editor}"
if [ -z "${UNITY_RUNNER:-}" ]; then
  if command -v flatpak >/dev/null && flatpak info com.unity.UnityHub >/dev/null 2>&1; then UNITY_RUNNER=flatpak; else UNITY_RUNNER=native; fi
fi

unity_check() {
  [ -x "$UNITY_EDITOR/Unity" ] || { echo "ERROR: Unity $UNITY_VERSION not found at $UNITY_EDITOR (install it with Unity Hub, or set UNITY_EDITOR)" >&2; return 1; }
}

# unity_run <logfile> <unity args...>
unity_run() {
  local log="$1"; shift
  local args=(-batchmode -nographics -silent-crashes -logFile "$log" "$@")
  echo "    (Unity $UNITY_VERSION, $UNITY_RUNNER, headless; log: $log)"
  if [ "$UNITY_RUNNER" = flatpak ]; then
    flatpak run --command="$UNITY_EDITOR/Unity" com.unity.UnityHub "${args[@]}" </dev/null >/dev/null 2>&1
  else
    "$UNITY_EDITOR/Unity" "${args[@]}" </dev/null >/dev/null 2>&1
  fi
}
