#!/usr/bin/env bash
# Builds the Map module (native/MicrosoftSwiftUIMap, MapKit) against the built core
# framework. Run scripts/build-ios-simulator.sh first. Output: .build/swiftui/MicrosoftSwiftUIMap.xcframework
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
package="$root/native/MicrosoftSwiftUIMap"
build="$root/.build/swiftui"
core="$build/MicrosoftSwiftUI.xcframework"
[[ -f "$core/Info.plist" ]] || { echo "Build the core first: bash scripts/build-ios-simulator.sh" >&2; exit 1; }

# The module compiles against the core .swiftinterface (with the SwiftUIGenerated SPI).
python3 "$root/tools/swiftui/generate.py" --check
rm -rf -- "$package/.core"
mkdir -p "$package/.core"
cp -R "$core" "$package/.core/"

run="$(mktemp -d "$build/map.XXXXXXXX")"
cleanup() {
    if [[ $? -eq 0 ]]; then rm -rf -- "$run"; else echo "Build failed; scratch preserved: $run" >&2; fi
}
trap cleanup EXIT

frameworks=()
archive() {
    (
        cd "$package"
        xcodebuild archive \
            -scheme MicrosoftSwiftUIMap \
            -destination "generic/platform=$1" \
            -archivePath "$run/$2.xcarchive" \
            -derivedDataPath "$run/DerivedData-$2" \
            ARCHS="${3:-arm64}" ONLY_ACTIVE_ARCH=NO SKIP_INSTALL=NO \
            BUILD_LIBRARY_FOR_DISTRIBUTION=YES CODE_SIGNING_ALLOWED=NO -quiet
    )
    local framework
    framework="$(find "$run/$2.xcarchive/Products" -maxdepth 6 \
        -type d -name MicrosoftSwiftUIMap.framework -print -quit)"
    [[ -n "$framework" ]] || { echo "Missing $1 framework in $run/$2.xcarchive" >&2; exit 1; }
    frameworks+=(-framework "$framework")
}

archive "iOS Simulator" ios-simulator
if [[ "${MSUI_SKIP_DEVICE:-0}" != 1 ]]; then archive "iOS" ios-device; fi
if [[ "${MSUI_SKIP_MACOS:-0}" != 1 ]]; then archive "macOS" macos "arm64 x86_64"; fi
xcodebuild -create-xcframework "${frameworks[@]}" -output "$run/MicrosoftSwiftUIMap.xcframework"
rm -rf -- "$build/MicrosoftSwiftUIMap.xcframework"
mv "$run/MicrosoftSwiftUIMap.xcframework" "$build/MicrosoftSwiftUIMap.xcframework"
echo "Framework: $build/MicrosoftSwiftUIMap.xcframework"
