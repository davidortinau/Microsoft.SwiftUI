#!/usr/bin/env bash
# Builds the native framework with all slices (iOS device, iOS simulator, macOS) and packs
# the Microsoft.SwiftUI and Microsoft.SwiftUI.Map packages (assemblies Microsoft.SwiftUI.Next and Microsoft.SwiftUI.Next.Map). Then checks that the resources.zip of each target framework has every slice.
# usage: scripts/pack-next.sh <version> <output-directory>
# NEXT_PACK_SKIP_NATIVE=1 uses the existing .build framework (the slice checks still run).
set -euo pipefail

version="${1:?usage: pack-next.sh <version> <output-directory>}"
output="${2:?usage: pack-next.sh <version> <output-directory>}"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"

if [[ "${NEXT_PACK_SKIP_NATIVE:-0}" != 1 ]]; then
    NEXT_SKIP_DEVICE=0 NEXT_SKIP_MACOS=0 bash "$root/scripts/build-next-ios-simulator.sh"
    NEXT_SKIP_DEVICE=0 NEXT_SKIP_MACOS=0 bash "$root/scripts/build-next-map.sh"
fi
# The binding build does not see new slices in an existing xcframework, so its resources.zip can stay
# stale. A full rebuild packs the current framework.
dotnet build "$root/src/Microsoft.SwiftUI.Next" -c Release --no-incremental -p:Version="$version" -p:NuGetAudit=false
dotnet pack "$root/src/Microsoft.SwiftUI.Next" -c Release --no-build -p:Version="$version" -o "$output" -p:NuGetAudit=false
dotnet build "$root/src/Microsoft.SwiftUI.Next.Map" -c Release --no-incremental -p:Version="$version" -p:NuGetAudit=false
dotnet pack "$root/src/Microsoft.SwiftUI.Next.Map" -c Release --no-build -p:Version="$version" -o "$output" -p:NuGetAudit=false

check="$(mktemp -d)"
trap 'rm -rf -- "$check"' EXIT
check_package() {
    local id="$1" assembly="$2" framework="$3" package="$output/$1.$version.nupkg"
    rm -rf "${check:?}"/*
    unzip -q "$package" -d "$check"
    found=0
    for zip in "$check"/lib/net*-*/"$assembly".resources.zip; do
        [[ -f "$zip" ]] || continue
        found=$((found + 1))
        tfm="$(basename "$(dirname "$zip")")"
        slices="$(unzip -p "$zip" "$framework.xcframework/Info.plist" \
            | plutil -extract AvailableLibraries json -o - - \
            | python3 -c 'import json,sys; print(" ".join(sorted(l["LibraryIdentifier"] for l in json.load(sys.stdin))))')"
        echo "$id $tfm: $slices"
        for slice in ios-arm64 ios-arm64-simulator macos-arm64_x86_64; do
            if [[ " $slices " != *" $slice "* ]]; then
                echo "Missing $slice in $id $tfm resources.zip" >&2
                exit 1
            fi
        done
    done
    if [[ $found -ne 2 ]]; then
        echo "Expected 2 $assembly.resources.zip files (ios, macos) in $package, found $found" >&2
        exit 1
    fi
    echo "Package: $package"
}
check_package Microsoft.SwiftUI Microsoft.SwiftUI.Next MicrosoftSwiftUINext
check_package Microsoft.SwiftUI.Map Microsoft.SwiftUI.Next.Map MicrosoftSwiftUINextMap
# The Map package uses core internals, so it must depend on exactly this core version.
unzip -p "$output/Microsoft.SwiftUI.Map.$version.nupkg" Microsoft.SwiftUI.Map.nuspec \
    | grep -q "id=\"Microsoft.SwiftUI\" version=\"\[$version\]\"" \
    || { echo "Microsoft.SwiftUI.Map must depend on Microsoft.SwiftUI [$version]" >&2; exit 1; }
