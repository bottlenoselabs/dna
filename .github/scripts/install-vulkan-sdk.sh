#!/usr/bin/env bash
set -euo pipefail

version="1.4.370.0"
installer="vulkansdk-windows-X64-$version.exe"
sha256="05b984f7279c82b5e4cee9db326ade1f759230fa07a37f5f1f486f158f3a4102"

case "$(uname -s)" in
  MINGW* | MSYS* | CYGWIN*)
    ;;
  *)
    echo "::error::The Vulkan SDK is installed only on Windows, where Zero C# links vulkan-1.lib."
    exit 1
    ;;
esac

folder="${RUNNER_TEMP:-/tmp}/vulkan-sdk-$version"
mkdir -p "$folder"
curl --fail --silent --show-error --location --output "$folder/$installer" "https://sdk.lunarg.com/sdk/download/$version/windows/$installer"

actual=$(sha256sum < "$folder/$installer" | cut -d ' ' -f 1)
if [[ "$actual" != "$sha256" ]]; then
  echo "::error::$installer has the SHA-256 $actual, not $sha256."
  exit 1
fi

root="C:\\VulkanSDK\\$version"
"$folder/$installer" --root "$root" --accept-licenses --default-answer --confirm-command install
echo "VULKAN_SDK=$root" >> "${GITHUB_ENV:-/dev/null}"
ls "/c/VulkanSDK/$version/Lib/vulkan-1.lib"
