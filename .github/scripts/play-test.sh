#!/usr/bin/env bash
set -uo pipefail

export MTL_DEBUG_LAYER=1

name="$1"
shift

folder=$(mktemp -d)
recording="$folder/input.recording"
replayed="$folder/replayed.txt"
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
  problems=$(grep -E "(^| )(warn|fail|crit): |^leak: " <<< "$output" || true)
  if [[ -n "$problems" ]]; then
    echo "::error::$name wrote problems when it $run: $problems"
    status=1
  fi
}

play "recorded its input" "$@" --no-window --frame-count 600 --frame-time 0.0166667 --record-input "$recording"

play "replayed its input" "$@" --no-window --replay-input "$recording" --record-input "$replayed"

frames=$(grep -c " Time " "$replayed" || true)
if [[ "$frames" != "600" ]]; then
  echo "::error::$name recorded and replayed $frames frames, not 600."
  status=1
fi

rm -rf "$folder"
exit $status
