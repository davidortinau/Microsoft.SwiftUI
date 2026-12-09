#!/usr/bin/env bash
# Builds the sample Swift extension (samples/SwiftUINext.SampleExtension) against the built core
# framework. Run scripts/build-next-ios-simulator.sh first. Output: .build/swiftui-next/NextSampleExtension.xcframework
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
package="$root/samples/SwiftUINext.SampleExtension"
build="$root/.build/swiftui-next"
core="$build/MicrosoftSwiftUINext.xcframework"
[[ -f "$core/Info.plist" ]] || { echo "Build the core first: bash scripts/build-next-ios-simulator.sh" >&2; exit 1; }

# The extension compiles against the core's .swiftinterface, as a third-party extension does.
rm -rf -- "$package/.core"
mkdir -p "$package/.core"
cp -R "$core" "$package/.core/"

run="$(mktemp -d "$build/ext.XXXXXXXX")"
cleanup() {
    if [[ $? -eq 0 ]]; then rm -rf -- "$run"; else echo "Build failed; scratch preserved: $run" >&2; fi
}
trap cleanup EXIT

frameworks=()
archive() {
    (
        cd "$package"
        xcodebuild archive \
            -scheme NextSampleExtension \
            -destination "generic/platform=$1" \
            -archivePath "$run/$2.xcarchive" \
            -derivedDataPath "$run/DerivedData-$2" \
            ARCHS="${3:-arm64}" ONLY_ACTIVE_ARCH=NO SKIP_INSTALL=NO \
            BUILD_LIBRARY_FOR_DISTRIBUTION=YES CODE_SIGNING_ALLOWED=NO -quiet
    )
    local framework
    framework="$(find "$run/$2.xcarchive/Products" -maxdepth 6 \
        -type d -name NextSampleExtension.framework -print -quit)"
    [[ -n "$framework" ]] || { echo "Missing $1 framework in $run/$2.xcarchive" >&2; exit 1; }
    frameworks+=(-framework "$framework")
}

archive "iOS Simulator" ios-simulator
if [[ "${NEXT_SKIP_DEVICE:-0}" != 1 ]]; then archive "iOS" ios-device; fi
if [[ "${NEXT_SKIP_MACOS:-0}" != 1 ]]; then archive "macOS" macos "arm64 x86_64"; fi
xcodebuild -create-xcframework "${frameworks[@]}" -output "$run/NextSampleExtension.xcframework"
rm -rf -- "$build/NextSampleExtension.xcframework"
mv "$run/NextSampleExtension.xcframework" "$build/NextSampleExtension.xcframework"
echo "Framework: $build/NextSampleExtension.xcframework"
