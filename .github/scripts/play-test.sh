#!/usr/bin/env bash
set -uo pipefail

name="$1"
shift

exit_code=0
output=$("$@" --no-window --frames 600 --frame-time 0.0166667 2>&1) || exit_code=$?
echo "== $name: exit code $exit_code"
echo "$output"

status=0
if [[ "$exit_code" != "0" ]]; then
  echo "::error::$name ended with exit code $exit_code, not 0."
  status=1
fi

problems=$(grep -E " (warning|error|critical): |^leak: " <<< "$output" || true)
if [[ -n "$problems" ]]; then
  echo "::error::$name wrote problems: $problems"
  status=1
fi

exit $status
