#!/usr/bin/env bash
set -uo pipefail

label=$1
order=$2
shift 2

export VK_KHRONOS_VALIDATION_DEBUG_ACTION=VK_DBG_LAYER_ACTION_LOG_MSG
export VK_KHRONOS_VALIDATION_LOG_FILENAME=stdout
export VK_KHRONOS_VALIDATION_REPORT_FLAGS=error,warn,info
export MESA_SHADER_CACHE_DIR="${MESA_SHADER_CACHE_DIR:-$(mktemp -d)}"

folder=$(mktemp -d)
start=$(date +%s.%N)
for name in "$@"; do
  timeout 10m "artifacts/bin/$name/debug/$name" -noColor -xml "$folder/$name.xml" > "$folder/$name.log" 2>&1 &
  if [[ "$order" == "one-by-one" ]]; then wait; fi
done

wait
end=$(date +%s.%N)
{
  awk -v label="$label" -v start="$start" -v end="$end" 'BEGIN { printf "== %s: %.0f s in all\n", label, end - start }'
  for name in "$@"; do
    total=$(grep -E "Total: [0-9]+" "$folder/$name.log" | tail -n 1 | sed -E 's/^ +//; s/, Errors: 0//; s/, Not Run: 0//')
    validated=$(grep -q "CreateInstance-status-message" "$folder/$name.log" && echo "validated" || echo "NOT validated")
    echo "   ${total:-$name ended without a total}, $validated"
  done
  echo "   shader cache: $(du -sh "$MESA_SHADER_CACHE_DIR" | cut -f1)"
} | tee -a times.txt
rm -rf "$folder"
