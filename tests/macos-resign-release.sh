#!/bin/sh
# Not needed for the normal Release run. Run the final universal app:
#   samples/SwiftUINext.Settings/bin/Release/net11.0-macos/Quiz Settings.app
# The SDK signs only that app. The per-RID apps in bin/Release/net11.0-macos/osx-arm64/ and osx-x64/
# are intermediate outputs: their MonoBundle dylibs were changed by install_name_tool and are not
# re-signed, so the OS kills them with SIGKILL (cs_invalid_page). This script ad hoc re-signs such an
# intermediate app, only for diagnosis.
set -eu
APP="$1"
for d in "$APP"/Contents/MonoBundle/*.dylib; do codesign --force -s - "$d"; done
codesign --force -s - "$APP"
codesign --verify --deep --strict "$APP" && echo "resigned: $APP"
