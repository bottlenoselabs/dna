#!/usr/bin/env bash
set -uo pipefail

way="$1"
seconds="$2"
folder="artifacts/zero-cs/bin/Games.ArenaOS/release"
game="$folder/Games.ArenaOS"
if [[ "${RUNNER_OS:-}" == "Windows" ]]; then game="$game.exe"; fi
work=$(mktemp -d)

if [[ "$way" == "start-without-library" ]]; then mv "$folder/Plugins/Game.txt" "$work/Game.txt"; fi
"$game" --no-window --frame-count 600 --frame-time 0.0166667 --record-input "$work/input.txt" || true

play() {
  local id="$1" runs=0 crashes=0 code
  while (( SECONDS < seconds && crashes < 5 )); do
    case "$way" in
      record) "$game" --no-window --frame-count 600 --frame-time 0.0166667 --record-input "$work/$id.txt" > "$work/$id.log" 2>&1 ;;
      replay) "$game" --no-window --replay-input "$work/input.txt" > "$work/$id.log" 2>&1 ;;
      *) "$game" --no-window --frame-count 1 --frame-time 0.0166667 > "$work/$id.log" 2>&1 ;;
    esac
    code=$?
    runs=$((runs + 1))
    if (( code != 0 )); then
      crashes=$((crashes + 1))
      { echo "== $way, player $id, run $runs: exit code $code"; cat "$work/$id.log"; } > "$work/$id.crash"
      cat "$work/$id.crash"
    fi
  done
  echo "== $way, player $id: $runs runs, $crashes crashes"
  (( crashes == 0 ))
}

status=0
pids=()
for id in 1 2 3 4; do play "$id" & pids+=("$!"); done
for pid in "${pids[@]}"; do wait "$pid" || status=1; done
if [[ -f "$work/Game.txt" ]]; then mv "$work/Game.txt" "$folder/Plugins/Game.txt"; fi
rm -rf "$work"
exit $status
