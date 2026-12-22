#!/bin/sh
# Not needed for the normal run. The sample builds a single-RID app for the host RID (see the G8a note in
# MicrosoftSwiftUI.Settings.csproj), and the SDK signs it:
#   samples/MicrosoftSwiftUI.Settings/bin/<Configuration>/net11.0-macos/<rid>/Quiz Settings.app
# In a universal build (RuntimeIdentifiers set), the SDK signs only the merged app. The per-RID apps
# are intermediate outputs: their MonoBundle dylibs were changed by install_name_tool and are not
# re-signed, so the OS kills them with SIGKILL (cs_invalid_page). This script ad hoc re-signs such an
# intermediate app, only for diagnosis.
set -eu
APP="$1"
for d in "$APP"/Contents/MonoBundle/*.dylib; do codesign --force -s - "$d"; done
codesign --force -s - "$APP"
codesign --verify --deep --strict "$APP" && echo "resigned: $APP"
