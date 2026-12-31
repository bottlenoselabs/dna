#!/usr/bin/env bash
set -euo pipefail

name="$1"
folder="$2"

if grep -q "App.BeginFrame" "$folder/$name.wasm"; then
  echo "$name for a browser has the profiler in it." >&2
  exit 1
fi

version=$(sed -n 's/.*"ZeroCSharp.Sdk": *"\([^"]*\)".*/\1/p' global.json)
tool="${NUGET_PACKAGES:-$HOME/.nuget/packages}/zerocsharp.sdk/$version/payload/tools/zero-bitcode/zero-bitcode.dll"
wasmtime=$(dotnet "$tool" tools wasmtime | tail -n 1)
recordings=$(dirname "$(mktemp -u)")

"$(dirname "$0")/play-test.sh" "$name with WebAssembly" "$wasmtime/wasmtime" run -W unknown-imports-trap=y --dir "$folder::." --dir "$recordings" "$folder/$name.wasm" "${@:3}"
