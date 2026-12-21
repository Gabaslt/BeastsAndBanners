#!/usr/bin/env bash
# Run on a computer with Unity 6000.0.40f1 + Android Build Support and a valid activated license.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
: "${UNITY_EDITOR:?Set UNITY_EDITOR to the absolute Unity editor executable}"
test -x "$UNITY_EDITOR"
mkdir -p "$ROOT/Builds/Android" "$ROOT/Logs"
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$ROOT" -buildTarget Android \
  -executeMethod BeastsAndBanners.Editor.BuildCommand.BuildAndroidCI -logFile "$ROOT/Logs/android-build.log"
python3 "$ROOT/Tools/verify_apk.py" "$ROOT/Builds/Android/BeastsAndBanners.apk" --require-signature
echo "Build and archive checks passed. Device playtesting is still required."
