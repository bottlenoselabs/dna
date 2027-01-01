#!/usr/bin/env bash
set -uo pipefail

export VK_KHRONOS_VALIDATION_DEBUG_ACTION=VK_DBG_LAYER_ACTION_LOG_MSG
export VK_KHRONOS_VALIDATION_LOG_FILENAME=stdout
export VK_KHRONOS_VALIDATION_REPORT_FLAGS=error,warn,info

folder=$(mktemp -d)
status=0
runs=()

for program in "$@"; do
  name=$(basename "$program")
  timeout 10m "$program" -noColor -verbose -xml "$folder/$name.xml" > "$folder/$name.log" 2>&1 &
  runs+=($!)
done

for program in "$@"; do
  name=$(basename "$program")
  log="$folder/$name.log"
  exit_code=0
  wait "${runs[0]}" || exit_code=$?
  runs=("${runs[@]:1}")
  echo "== $name: exit code $exit_code"
  tail -n 1 "$log"
  if [[ -f "$folder/$name.xml" ]]; then
    echo "   The slowest, with their seconds and how many tests they are:"
    grep -o '<test [^>]*>' "$folder/$name.xml" \
      | sed -E 's/.* time="([^"]*)".* method="([^"]*)".*/\2 \1/' \
      | awk '{ seconds[$1] += $2; count[$1]++ } END { for (test in seconds) printf "%8.1f %5d  %s\n", seconds[test], count[test], test }' \
      | sort -rn \
      | head -n 10
  fi

  if [[ "$exit_code" != "0" ]]; then
    echo "::error::$name ended with exit code $exit_code, not 0."
    cat "$log"
    status=1
  fi

  if ! grep -q "Validation Information: .*CreateInstance-status-message" "$log"; then
    echo "::error::$name ran without Vulkan's validation layer."
    status=1
  fi

  if grep -q "This computer has no .*GPU" "$log"; then
    echo "::error::$name skipped tests, because DNA couldn't use the GPU."
    status=1
  fi

  problems=$(awk '
    / \[STARTING\]$/ { match($0, /bottlenoselabs[^ ]*/); test = substr($0, RSTART, RLENGTH) }
    /Validation .*(Error|Warning): / { problem = $0; getline; print test ": " problem " " $0 }
  ' "$log")
  if [[ -n "$problems" ]]; then
    echo "::error::Vulkan's validation layer found $(wc -l <<< "$problems") problems in $name."
    echo "$problems"
    status=1
  fi
done

rm -rf "$folder"
exit $status
