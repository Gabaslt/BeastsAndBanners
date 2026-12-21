#!/usr/bin/env bash
# Optional manual-device test. Installs without removing previous app data.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
APK="${1:-$ROOT/Builds/Android/BeastsAndBanners.apk}"
PKG=com.beastsandbanners.game
command -v adb >/dev/null || { echo "Android platform-tools (adb) required." >&2; exit 1; }
adb get-state | grep -qx device
adb install -r "$APK"
adb shell am force-stop "$PKG"
adb shell monkey -p "$PKG" -c android.intent.category.LAUNCHER 1
sleep 12
pid="$(adb shell pidof "$PKG" | tr -d '\r')"
test -n "$pid" || { echo "App process absent after launch." >&2; exit 1; }
mkdir -p "$ROOT/Logs"
adb logcat -d --pid="$pid" > "$ROOT/Logs/android-smoke.log"
if grep -E 'FATAL EXCEPTION|Fatal signal|AndroidRuntime: Process:' "$ROOT/Logs/android-smoke.log"; then
  echo "Potential fatal crash in app log." >&2; exit 1
fi
adb exec-out screencap -p > "$ROOT/Logs/android-smoke.png"
echo "Process launch smoke passed; inspect screenshot and perform manual gameplay tests."
