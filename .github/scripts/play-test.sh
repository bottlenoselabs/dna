#!/usr/bin/env bash
set -uo pipefail

name="$1"
shift

recording=$(mktemp)
pictures=$(mktemp -d)/pictures
status=0

play() {
  local run="$1"
  shift
  local exit_code=0
  local output
  output=$("$@" 2>&1) || exit_code=$?
  echo "== $name, $run: exit code $exit_code"
  echo "$output"

  if [[ "$exit_code" != "0" ]]; then
    echo "::error::$name ended with exit code $exit_code, not 0, when it $run."
    status=1
  fi

  local problems
  problems=$(grep -E " (warning|error|critical): |^leak: " <<< "$output" || true)
  if [[ -n "$problems" ]]; then
    echo "::error::$name wrote problems when it $run: $problems"
    status=1
  fi
}

play "recorded its input" "$@" --no-window --frames 600 --frame-time 0.0166667 --record "$recording" --pictures "$pictures" --picture-every 300

for frame in 000300 000600; do
  if [[ "$(head -c 4 "$pictures/$frame.png" 2> /dev/null | tail -c 3)" != "PNG" ]]; then
    echo "::error::$name didn't write a picture of frame $frame."
    status=1
  fi
done

count=$(find "$pictures" -type f | wc -l | tr -d ' ')
if [[ "$count" != "2" ]]; then
  echo "::error::$name wrote $count pictures, not 2."
  status=1
fi

frames=$(grep -c " Time " "$recording" || true)
if [[ "$frames" != "600" ]]; then
  echo "::error::$name recorded $frames frames, not 600."
  status=1
fi

play "replayed its input" "$@" --no-window --replay "$recording"

rm -rf "$recording" "$(dirname "$pictures")"
exit $status
