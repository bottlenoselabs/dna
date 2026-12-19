#!/usr/bin/env bash
set -euo pipefail

version="15.32.0"

case "$(uname -s)" in
  Darwin)
    channel="darwin-arm64"
    sha256="f1c460f08c02686b49f8da74344e5578ece9ea1a8bae1779445b5d98e0a794b3"
    ;;
  Linux)
    channel="linux-amd64"
    sha256="2335971394ef6596f95ded0833e85ee28755e13761716ef4c91d6b11f69162f5"
    ;;
  MINGW* | MSYS* | CYGWIN*)
    channel="windows-amd64"
    sha256="5902c488b86bb3518ca00bf4e706d7687f229e3f0f28653cd943348ea9ec8878"
    ;;
  *)
    echo "::error::There's no butler for $(uname -s)."
    exit 1
    ;;
esac

folder="${RUNNER_TEMP:-/tmp}/butler-$version"
archive="butler-$channel.zip"
mkdir -p "$folder"
curl --fail --silent --show-error --location --output "$folder/$archive" "https://broth.itch.zone/butler/$channel/$version/archive/default"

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
chmod +x "$folder/butler"*
echo "$folder" >> "${GITHUB_PATH:-/dev/null}"
"$folder/butler" -V
