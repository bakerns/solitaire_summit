#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_PATH="${SOLITAIRE_SUMMIT_PROJECT_PATH:-$(cd "$SCRIPT_DIR/.." && pwd)}"
UNITY_PATH="${UNITY_PATH:-/Applications/Unity/Hub/Editor/6000.5.4f1/Unity.app/Contents/MacOS/Unity}"
BUILD_PATH="${SOLITAIRE_SUMMIT_IOS_BUILD_PATH:-/Users/nicholasbaker/Unity-SolitaireSummit-Builds}"
DERIVED_DATA_PATH="${SOLITAIRE_SUMMIT_DERIVED_DATA_PATH:-$BUILD_PATH/DerivedData}"
TEAM_ID="${SOLITAIRE_SUMMIT_IOS_TEAM_ID:-AT55TS42Y8}"
BUNDLE_ID="${SOLITAIRE_SUMMIT_IOS_BUNDLE_ID:-com.nicholasbaker.solitaire_summit}"
CONFIGURATION="${SOLITAIRE_SUMMIT_IOS_CONFIGURATION:-Release}"
DEVELOPMENT_BUILD="${SOLITAIRE_SUMMIT_IOS_DEVELOPMENT_BUILD:-0}"
SCHEME="${SOLITAIRE_SUMMIT_IOS_SCHEME:-Unity-iPhone}"
DEVICE_ID="${SOLITAIRE_SUMMIT_IOS_DEVICE_ID:-}"
CLEAN_LEGACY_APPS="${SOLITAIRE_SUMMIT_CLEAN_LEGACY_APPS:-1}"
LEGACY_BUNDLE_IDS=(
  "com.Unity-Technologies.com.unity.template.urp-blank"
  "com.unity3d.Unity-iPhone"
  "com.unity3d.SolitaireSummit"
)

if [[ ! -x "$UNITY_PATH" ]]; then
  echo "Unity executable not found at: $UNITY_PATH" >&2
  exit 1
fi

if [[ -z "$DEVICE_ID" ]]; then
  DEVICE_JSON="$(mktemp -t solitaire_summit-devices.XXXXXX.json)"
  xcrun devicectl list devices --json-output "$DEVICE_JSON" >/dev/null
  DEVICE_ID="$(python3 - "$DEVICE_JSON" <<'PY'
import json
import sys

with open(sys.argv[1], encoding="utf-8") as handle:
    data = json.load(handle)

for device in data.get("result", {}).get("devices", []):
    hardware = device.get("hardwareProperties", {})
    properties = device.get("deviceProperties", {})
    connection = device.get("connectionProperties", {})
    if hardware.get("deviceType") != "iPhone":
        continue
    if properties.get("bootState") != "booted":
        continue
    if connection.get("pairingState") != "paired":
        continue
    print(hardware.get("udid") or device.get("identifier", ""))
    break
PY
)"
  rm -f "$DEVICE_JSON"
fi

if [[ -z "$DEVICE_ID" ]]; then
  echo "No paired available iPhone found. Connect/unlock your iPhone, or set SOLITAIRE_SUMMIT_IOS_DEVICE_ID." >&2
  exit 1
fi

echo "Exporting Unity iOS project..."
SOLITAIRE_SUMMIT_IOS_BUILD_PATH="$BUILD_PATH" \
SOLITAIRE_SUMMIT_IOS_TEAM_ID="$TEAM_ID" \
SOLITAIRE_SUMMIT_IOS_BUNDLE_ID="$BUNDLE_ID" \
SOLITAIRE_SUMMIT_IOS_DEVELOPMENT_BUILD="$DEVELOPMENT_BUILD" \
"$UNITY_PATH" \
  -batchmode \
  -quit \
  -projectPath "$PROJECT_PATH" \
  -executeMethod SolitaireSummit.Editor.SolitaireSummitIosBuild.BuildIosForDevice \
  -logFile "$BUILD_PATH/unity-ios-build.log"

XCODE_PROJECT="$BUILD_PATH/Unity-iPhone.xcodeproj"
if [[ ! -d "$XCODE_PROJECT" ]]; then
  echo "Expected Xcode project was not created: $XCODE_PROJECT" >&2
  exit 1
fi

echo "Building for device $DEVICE_ID..."
xcodebuild \
  -project "$XCODE_PROJECT" \
  -scheme "$SCHEME" \
  -configuration "$CONFIGURATION" \
  -destination "id=$DEVICE_ID" \
  -derivedDataPath "$DERIVED_DATA_PATH" \
  DEVELOPMENT_TEAM="$TEAM_ID" \
  CODE_SIGN_STYLE=Automatic \
  -allowProvisioningUpdates \
  build

APP_PATH="$(find "$DERIVED_DATA_PATH/Build/Products/$CONFIGURATION-iphoneos" -maxdepth 1 -name '*.app' -type d | head -n 1)"
if [[ -z "$APP_PATH" ]]; then
  echo "Built app was not found under $DERIVED_DATA_PATH/Build/Products/$CONFIGURATION-iphoneos" >&2
  exit 1
fi

if [[ "$CLEAN_LEGACY_APPS" == "1" ]]; then
  for LEGACY_BUNDLE_ID in "${LEGACY_BUNDLE_IDS[@]}"; do
    if [[ "$LEGACY_BUNDLE_ID" == "$BUNDLE_ID" ]]; then
      continue
    fi

    echo "Removing old prototype app if present: $LEGACY_BUNDLE_ID"
    xcrun devicectl device uninstall app --device "$DEVICE_ID" "$LEGACY_BUNDLE_ID" --quiet || true
  done
fi

echo "Installing $APP_PATH..."
xcrun devicectl device install app --device "$DEVICE_ID" "$APP_PATH"

echo "Launching $BUNDLE_ID..."
xcrun devicectl device process launch --device "$DEVICE_ID" "$BUNDLE_ID" || {
  echo "Installed successfully, but launch failed. Open SolitaireSummit manually on the phone." >&2
}

echo "Done."
