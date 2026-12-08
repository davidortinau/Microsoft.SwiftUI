#!/bin/sh
# Ad-hoc re-sign a macOS Release .app: each MonoBundle dylib, then the bundle.
# Without this, Release runs are killed with SIGKILL (Code Signature Invalid, cs_invalid_page) on MonoBundle dylibs (G8a item 3).
set -eu
APP="$1"
for d in "$APP"/Contents/MonoBundle/*.dylib; do codesign --force -s - "$d"; done
codesign --force -s - "$APP"
codesign --verify --deep --strict "$APP" && echo "resigned: $APP"
