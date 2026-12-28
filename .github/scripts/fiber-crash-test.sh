#!/usr/bin/env bash
set -euo pipefail

runner="$1"
test="WhenAJobCrashesOnItsFiber"

for crash in null stack large-stack; do
  if output=$(DNA_TESTS_FIBER_CRASH="$crash" "$runner" "$test" --no-catch 2>&1); then
    echo "$output"
    echo "A job crashed on its fiber ($crash), and the program didn't stop."
    exit 1
  fi

  echo "$output"
  if ! grep -q "$test" <<< "$output"; then
    echo "The test didn't start."
    exit 1
  fi

  message="The game crashed: it used memory that isn't its own"
  if [ "$(uname)" != "Darwin" ] && [ "$crash" != "null" ]; then
    message="The game crashed: it ran out of stack."
  fi

  if [ "$(uname)" != "Linux" ] && ! grep -q "$message" <<< "$output"; then
    echo "The program stopped ($crash), but didn't say '$message'."
    exit 1
  fi
done
