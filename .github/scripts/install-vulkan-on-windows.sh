#!/usr/bin/env bash
set -euo pipefail

loader_version="1.4.370.0"
loader="VulkanRT-X64-$loader_version-Components"
loader_sha256="c6da9e9a9cd77302e93fa4d1c5e1bbe7587abad80108d5dbebebe0d9ee9dd82f"
mesa_version="26.3.3"
mesa="mesa3d-$mesa_version-release-msvc"
mesa_sha256="13e1eac06eae95235d9fc539479e76249aae620073db2a9f3724c25a4d92f48c"

folder="$(cygpath "$RUNNER_TEMP")/vulkan"
mkdir -p "$folder"

download() {
  local url="$1"
  local archive="$2"
  local sha256="$3"
  curl --fail --silent --show-error --location --output "$folder/$archive" "$url"

  local actual
  actual=$(sha256sum < "$folder/$archive" | cut -d ' ' -f 1)
  if [[ "$actual" != "$sha256" ]]; then
    echo "::error::$archive has the SHA-256 $actual, not $sha256."
    exit 1
  fi

  7z x -y -bso0 -bsp0 "-o$(cygpath -w "$folder")" "$(cygpath -w "$folder/$archive")"
}

download "https://sdk.lunarg.com/sdk/download/$loader_version/windows/$loader.zip" "$loader.zip" "$loader_sha256"
download "https://github.com/pal1000/mesa-dist-win/releases/download/$mesa_version/$mesa.7z" "$mesa.7z" "$mesa_sha256"

cp "$folder/$loader/x64/vulkan-1.dll" "$(cygpath --sysdir)/"
MSYS_NO_PATHCONV=1 reg add 'HKLM\SOFTWARE\Khronos\Vulkan\Drivers' /v "$(cygpath -w "$folder/x64/lvp_icd.x86_64.json")" /t REG_DWORD /d 0 /f
"$folder/$loader/x64/vulkaninfo.exe" --summary
