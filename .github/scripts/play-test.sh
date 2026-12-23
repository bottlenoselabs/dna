#!/usr/bin/env bash
set -uo pipefail

name="$1"
shift

recording=$(mktemp)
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
  problems=$(grep -E "(^| )(warning|error|critical): |^leak: " <<< "$output" || true)
  if [[ -n "$problems" ]]; then
    echo "::error::$name wrote problems when it $run: $problems"
    status=1
  fi
}

play "recorded its input" "$@" --no-window --frame-count 600 --frame-time 0.0166667 --record-input "$recording"

frames=$(grep -c " Time " "$recording" || true)
if [[ "$frames" != "600" ]]; then
  echo "::error::$name recorded $frames frames, not 600."
  status=1
fi

play "replayed its input" "$@" --no-window --replay-input "$recording"

rm -f "$recording"
exit $status
