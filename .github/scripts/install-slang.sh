#!/usr/bin/env bash
set -euo pipefail

version="2026.24.1"

case "$(uname -s)" in
  Darwin)
    archive="slang-$version-macos-aarch64.zip"
    sha256="42ae4a04ff206876e479923eb14047623eb2194e464874d07bcf220eb9f055f3"
    ;;
  Linux)
    archive="slang-$version-linux-x86_64.zip"
    sha256="b5a083222eb21cbe85e33cabeed104685a3ed749ce1115a6d3fb19fd2753a34b"
    ;;
  MINGW* | MSYS* | CYGWIN*)
    archive="slang-$version-windows-x86_64.zip"
    sha256="ce59e80bc83f2d7356e77ee5bb91ba28fa22efed293c1215e1cf3ed99c2a4cd2"
    ;;
  *)
    echo "::error::There's no Slang for $(uname -s)."
    exit 1
    ;;
esac

folder="${RUNNER_TEMP:-/tmp}/slang-$version"
mkdir -p "$folder"
curl --fail --silent --show-error --location --output "$folder/$archive" "https://github.com/shader-slang/slang/releases/download/v$version/$archive"

if command -v sha256sum > /dev/null; then
  actual=$(sha256sum < "$folder/$archive" | cut -d ' ' -f 1)
else
  actual=$(shasum -a 256 < "$folder/$archive" | cut -d ' ' -f 1)
fi

if [[ "$actual" != "$sha256" ]]; then
  echo "::error::$archive has the SHA-256 $actual, not $sha256."
  exit 1
fi

if command -v unzip > /dev/null; then
  unzip -q -o "$folder/$archive" -d "$folder"
else
  powershell.exe -NoProfile -NonInteractive -Command "Expand-Archive -Force -LiteralPath '$(cygpath -w "$folder/$archive")' -DestinationPath '$(cygpath -w "$folder")'"
fi
echo "$folder/bin" >> "${GITHUB_PATH:-/dev/null}"
"$folder/bin/slangc" -v
