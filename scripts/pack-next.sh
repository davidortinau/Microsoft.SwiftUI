#!/usr/bin/env bash
# Builds the native framework with all slices (iOS device, iOS simulator, macOS) and packs
# Microsoft.SwiftUI.Next. Then checks that the resources.zip of each target framework has every slice.
# usage: scripts/pack-next.sh <version> <output-directory>
# NEXT_PACK_SKIP_NATIVE=1 uses the existing .build framework (the slice checks still run).
set -euo pipefail

version="${1:?usage: pack-next.sh <version> <output-directory>}"
output="${2:?usage: pack-next.sh <version> <output-directory>}"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"

[[ "${NEXT_PACK_SKIP_NATIVE:-0}" == 1 ]] || NEXT_SKIP_DEVICE=0 NEXT_SKIP_MACOS=0 bash "$root/scripts/build-next-ios-simulator.sh"
# The binding build does not see new slices in an existing xcframework, so its resources.zip can stay
# stale. A full rebuild packs the current framework.
dotnet build "$root/src/Microsoft.SwiftUI.Next" -c Release --no-incremental -p:Version="$version" -p:NuGetAudit=false
dotnet pack "$root/src/Microsoft.SwiftUI.Next" -c Release --no-build -p:Version="$version" -o "$output" -p:NuGetAudit=false

package="$output/Microsoft.SwiftUI.Next.$version.nupkg"
check="$(mktemp -d)"
trap 'rm -rf -- "$check"' EXIT
unzip -q "$package" -d "$check"
for zip in "$check"/lib/net*-*/Microsoft.SwiftUI.Next.resources.zip; do
    tfm="$(basename "$(dirname "$zip")")"
    slices="$(unzip -p "$zip" MicrosoftSwiftUINext.xcframework/Info.plist \
        | plutil -extract AvailableLibraries json -o - - \
        | python3 -c 'import json,sys; print(" ".join(sorted(l["LibraryIdentifier"] for l in json.load(sys.stdin))))')"
    echo "$tfm: $slices"
    for slice in ios-arm64 ios-arm64-simulator macos-arm64_x86_64; do
        if [[ " $slices " != *" $slice "* ]]; then
            echo "Missing $slice in $tfm resources.zip" >&2
            exit 1
        fi
    done
done
echo "Package: $package"
