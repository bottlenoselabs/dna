#!/usr/bin/env bash
set -euo pipefail

runner="$1"
test="WhenAJobUsesUpItsFibersStack"

if output=$(DNA_TESTS_OVERFLOW=1 "$runner" "$test" 2>&1); then
  echo "$output"
  echo "A job used up its fiber's stack, and the program didn't stop."
  exit 1
fi

echo "$output"
if ! grep -q "$test" <<< "$output"; then
  echo "The test didn't start."
  exit 1
fi

if [ "$(uname)" = "Darwin" ] && ! grep -q "The game crashed" <<< "$output"; then
  echo "The program stopped, but didn't say that it crashed."
  exit 1
fi
