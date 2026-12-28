#!/usr/bin/env bash
set -uo pipefail

first="$1"
second="$2"
shift 2
status=0

for name in "$@"; do
  states=$(grep -c " State " "$first/$name.txt" || true)
  if [[ "$states" != "600" ]]; then
    echo "::error::$name has $states states in $first, not 600."
    status=1
  elif difference=$(diff "$first/$name.txt" "$second/$name.txt"); then
    echo "$name has the same state in $first and $second in all $states frames."
  else
    echo "::error::$name differs between $first and $second. The first differences:"
    head -n 10 <<< "$difference"
    status=1
  fi
done

exit $status
