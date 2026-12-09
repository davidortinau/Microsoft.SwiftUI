#!/bin/bash
# usage: run-scroll-onscreen.sh <kind> <binary> <mode> <root>
kind=$1; bin=$2; mode=$3; d=$4/$mode/$kind; mkdir -p "$d"; : > "$d/runner.log"
GAP_MODE=$mode PROBE_OUTPUT=$d PROBE_SCROLL_BOTTOM=1 PROBE_RESIZE=1280,420 "$bin" > "$d/app.log" 2>&1 & pid=$!
# Wait for a log line, up to 10 s. The apps log WINDOW at 3 s, RESIZED at 4 s and SCROLLED at 6 s.
await() { for _ in $(seq 1 40); do grep -q "$1" "$d/app.log" && return 0; sleep 0.25; done; return 1; }
fail() { echo "$1 exit=1" >> "$d/runner.log"; kill $pid 2>/dev/null; wait $pid; exit 1; }
await '^WINDOW' || fail "SCREEN no WINDOW line in 10 s"
await '^RESIZED' || fail "SCREEN no RESIZED line in 10 s"
[ "$(grep -c '^WINDOW' "$d/app.log")" = 1 ] || fail "SCREEN expected one WINDOW line"
w=$(grep '^WINDOW' "$d/app.log" | cut -d' ' -f2)
sleep 0.5; screencapture -o -x -l "$w" "$d/onscreen-top.png"; echo "SCREEN top window=$w exit=$?" >> "$d/runner.log"
grep -q '^SCROLLED' "$d/app.log" && fail "SCREEN top image taken after the scroll"
await '^SCROLLED' || fail "SCREEN no SCROLLED line in 10 s"
sleep 1; screencapture -o -x -l "$w" "$d/onscreen-bottom.png"; echo "SCREEN bottom window=$w exit=$?" >> "$d/runner.log"
wait $pid; echo "APP exit=$?" >> "$d/runner.log"
