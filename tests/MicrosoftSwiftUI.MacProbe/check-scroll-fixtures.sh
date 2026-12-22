#!/bin/bash
# Runs measure-scroll-onscreen.py on the committed fixtures: pass must give EXIT 0, red-* EXIT 1.
here=$(cd "$(dirname "$0")" && pwd); tmp=$(mktemp -d); status=0
for fixture in "$here"/fixtures/scroll-onscreen/*/; do
    name=$(basename "$fixture"); cp -R "$fixture" "$tmp/$name"
    for kind in plain dotnet; do
        # The logs name the folder of the original run; point them at the copy.
        sed -i '' -E "s#^CAPTURE [^ ]*/([^/ ]+) #CAPTURE $tmp/$name/$kind/\1 #" "$tmp/$name/$kind/app.log"
    done
    python3 "$here/measure-scroll-onscreen.py" "$tmp/$name" > "$tmp/$name.log" 2>&1; code=$?
    want=1; [ "$name" = pass ] && want=0
    echo "$name EXIT $code (want $want): $(tail -1 "$tmp/$name.log")"
    [ "$code" = "$want" ] || status=1
done
rm -rf "$tmp"; exit $status
