#!/usr/bin/env bash

set -euo pipefail

plugins="$1/Plugins"
game="$1/$2"
log=$(mktemp)

wait_for() {
  for _ in $(seq 1 300); do
    if grep -q "$1" "$log"; then
      return 0
    fi

    sleep 0.1
  done

  echo "::error::The game didn't write '$1' in 30 seconds."
  cat "$log"
  return 1
}

write_build() {
  for _ in $(seq 1 50); do
    if echo "$1" 2> /dev/null > "$plugins/Game.txt"; then
      return 0
    fi

    sleep 0.1
  done

  echo "::error::'$plugins/Game.txt' couldn't be written in 5 seconds."
  return 1
}

clean_up() {
  kill "$pid" 2> /dev/null || true
  wait "$pid" 2> /dev/null || true
  write_build "$build" || true
  rm -f "$plugins/Game.swapped."* "$log" || true
}

run_command() {
  local arguments=()
  while IFS= read -r argument; do
    arguments+=("$argument")
  done < <(tr -d '\r' < "$1")

  "${arguments[@]}" < /dev/null
}

run_command "$1/BuildWatchCode.txt"
echo Failed > "$1/CodeState.txt"
run_command "$1/WatchCode.txt"
if [ "$(cat "$1/CodeState.txt")" != "Ready" ]; then
  echo "::error::WatchCode didn't clear an old state of the code's build."
  exit 1
fi

build=$(tr -d '\r\n' < "$plugins/Game.txt")
library=$(ls "$plugins/Game.$build".*)
"$game" "${@:3}" --no-window --frame-time 0.25 --frame-count 100000000 > "$log" 2>&1 &
pid=$!
trap clean_up EXIT

wait_for "systems from its library"
cp "$library" "$plugins/Game.swapped.${library##*.}"
write_build "swapped"
wait_for "systems from its library's new build"
sleep 1
if ! kill -0 "$pid"; then
  echo "::error::The game ended after its library was swapped."
  cat "$log"
  exit 1
fi

cat "$log"
