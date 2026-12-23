#!/usr/bin/env bash
set -uo pipefail

name="$1"
shift

recording=$(mktemp)
output=$(mktemp)
status=0

"$@" --no-window --frame-time 0.0166667 --record-input "$recording" > "$output" 2>&1 &
pid=$!
sleep 3
kill -INT "$pid"

for _ in $(seq 1 100); do
  kill -0 "$pid" 2> /dev/null || break
  sleep 0.1
done

if kill -0 "$pid" 2> /dev/null; then
  kill -KILL "$pid"
  echo "::error::$name didn't stop within 10 seconds of Ctrl+C."
  status=1
fi

exit_code=0
wait "$pid" || exit_code=$?
echo "== $name, stopped with Ctrl+C: exit code $exit_code"
cat "$output"

if [[ "$exit_code" != "0" ]]; then
  echo "::error::$name ended with exit code $exit_code, not 0, when it was stopped with Ctrl+C."
  status=1
fi

if ! grep -q "asked to with Ctrl+C" "$output"; then
  echo "::error::$name didn't say that it stopped because of Ctrl+C."
  status=1
fi

problems=$(grep -E "(^| )(warning|error|critical): |^leak: " "$output" || true)
if [[ -n "$problems" ]]; then
  echo "::error::$name wrote problems when it was stopped with Ctrl+C: $problems"
  status=1
fi

frames=$(grep -c " Time " "$recording" || true)
last=$(tail -n 1 "$recording" | cut -d ' ' -f 1)
if [[ "$frames" == "0" || "$last" != "$frames" ]]; then
  echo "::error::$name recorded $frames frames, and its last line is for frame $last: the recording wasn't written to the end."
  status=1
fi

rm -f "$recording" "$output"
exit $status
