#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
package="$root/native/MicrosoftSwiftUINext"
build="$root/.build/swiftui-next"
mkdir -p "$build"
run="$(mktemp -d "$build/build.XXXXXXXX")"
# Remove the scratch run only after success; a failed run stays for diagnosis.
cleanup() {
    if [[ $? -eq 0 ]]; then
        rm -rf -- "$run"
    else
        echo "Build failed; scratch preserved: $run" >&2
    fi
}
trap cleanup EXIT

python3 "$root/tools/swiftui-next/generate.py" --check
# Run the Swift spec parser tests (animation, font) before any archive.
(cd "$package" && swift test --scratch-path "$build/swift-test")
archive() {
    (
        cd "$package"
        xcodebuild archive \
            -scheme MicrosoftSwiftUINext \
            -destination "generic/platform=$1" \
            -archivePath "$run/$2.xcarchive" \
            -derivedDataPath "$run/DerivedData-$2" \
            ARCHS="${3:-arm64}" ONLY_ACTIVE_ARCH=NO SKIP_INSTALL=NO \
            BUILD_LIBRARY_FOR_DISTRIBUTION=YES CODE_SIGNING_ALLOWED=NO -quiet
    )
    local framework
    framework="$(find "$run/$2.xcarchive/Products" -maxdepth 6 \
        -type d -name MicrosoftSwiftUINext.framework -print -quit)"
    if [[ -z "$framework" ]]; then
        echo "Missing $1 framework in $run/$2.xcarchive" >&2
        exit 1
    fi
    # An SPM archive leaves the Swift module out of the framework. Add the stable text interfaces so
    # that a Swift extension can import MicrosoftSwiftUINext from the shipped framework (G8b).
    local module
    module="$(find "$run/DerivedData-$2" -path "*BuildProductsPath*" -type d \
        -name MicrosoftSwiftUINext.swiftmodule -print -quit)"
    if [[ -z "$module" ]]; then
        echo "Missing $1 Swift module in $run/DerivedData-$2" >&2
        exit 1
    fi
    local modules="$framework/Modules"
    if [[ -d "$framework/Versions/A" ]]; then
        modules="$framework/Versions/A/Modules"
        ln -sfn Versions/Current/Modules "$framework/Modules"
    fi
    mkdir -p "$modules/MicrosoftSwiftUINext.swiftmodule"
    cp "$module"/*.swiftinterface "$module"/*.swiftdoc "$modules/MicrosoftSwiftUINext.swiftmodule/"
    frameworks+=(-framework "$framework")
}

frameworks=()
archive "iOS Simulator" ios-simulator
# NEXT_SKIP_DEVICE=1 skips the iPhoneOS slice for a faster simulator-only build.
if [[ "${NEXT_SKIP_DEVICE:-0}" != 1 ]]; then
    archive "iOS" ios-device
fi
# NEXT_SKIP_MACOS=1 skips the macOS slice.
if [[ "${NEXT_SKIP_MACOS:-0}" != 1 ]]; then
    archive "macOS" macos "arm64 x86_64"
fi
xcodebuild -create-xcframework "${frameworks[@]}" \
    -output "$run/MicrosoftSwiftUINext.xcframework"

output="$build/MicrosoftSwiftUINext.xcframework"
# Keep only the newest previous framework as the rollback.
previous="$build/MicrosoftSwiftUINext.previous.xcframework"
if [[ -e "$output" ]]; then
    rm -rf -- "$previous"
    mv "$output" "$previous"
    echo "Rollback: $previous"
fi
mv "$run/MicrosoftSwiftUINext.xcframework" "$output"
echo "Framework: $output"
