#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
package="$root/native/MicrosoftSwiftUINext"
build="$root/.build/swiftui-next"
mkdir -p "$build"
run="$(mktemp -d "$build/build.XXXXXXXX")"

python3 "$root/tools/swiftui-next/generate.py" --check
(
    cd "$package"
    xcodebuild archive \
        -scheme MicrosoftSwiftUINext \
        -destination "generic/platform=iOS Simulator" \
        -archivePath "$run/ios-simulator.xcarchive" \
        -derivedDataPath "$run/DerivedData" \
        ARCHS=arm64 ONLY_ACTIVE_ARCH=NO SKIP_INSTALL=NO \
        BUILD_LIBRARY_FOR_DISTRIBUTION=YES CODE_SIGNING_ALLOWED=NO -quiet
)
framework="$(find "$run/ios-simulator.xcarchive/Products" -maxdepth 6 \
    -type d -name MicrosoftSwiftUINext.framework -print -quit)"
if [[ -z "$framework" ]]; then
    echo "Missing simulator framework in $run/ios-simulator.xcarchive" >&2
    exit 1
fi
xcodebuild -create-xcframework \
    -framework "$framework" \
    -output "$run/MicrosoftSwiftUINext.xcframework"

output="$build/MicrosoftSwiftUINext.xcframework"
if [[ -e "$output" ]]; then
    mv "$output" "$run/previous.xcframework"
fi
mv "$run/MicrosoftSwiftUINext.xcframework" "$output"
echo "Simulator framework: $output"
