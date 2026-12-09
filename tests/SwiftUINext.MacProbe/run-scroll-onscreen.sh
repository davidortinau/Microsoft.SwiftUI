#!/bin/bash
# usage: run-scroll-onscreen.sh <kind> <binary> <mode> <root>
kind=$1; bin=$2; mode=$3; d=$4/$mode/$kind; mkdir -p "$d"
GAP_MODE=$mode PROBE_OUTPUT=$d PROBE_SCROLL_BOTTOM=1 PROBE_RESIZE=1280,420 "$bin" > "$d/app.log" 2>&1 & pid=$!
sleep 5; w=$(grep -m1 '^WINDOW' "$d/app.log" | cut -d' ' -f2)
screencapture -o -x -l "$w" "$d/onscreen-top.png"; echo "SCREEN top window=$w exit=$?" >> "$d/runner.log"
sleep 3; screencapture -o -x -l "$w" "$d/onscreen-bottom.png"; echo "SCREEN bottom window=$w exit=$?" >> "$d/runner.log"
wait $pid; echo "APP exit=$?" >> "$d/runner.log"
