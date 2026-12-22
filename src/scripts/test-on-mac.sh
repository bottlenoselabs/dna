#!/usr/bin/env bash
set -uo pipefail

has_browser=false
if [[ $# == 1 && "$1" == "--browser" ]]; then
  has_browser=true
elif [[ $# != 0 ]]; then
  echo "Usage: test-on-mac.sh [--browser]" >&2
  exit 1
fi

cd "$(dirname "$0")/../.."

chrome="/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
browser_play="src/cs/production/tools/BrowserPlay/BrowserPlay.cs"
publish="artifacts/zero-cs/publish"
games="examples/Triangle games/PlanetOS games/ArenaOS"
logs=$(mktemp -d)

run() {
  local name="$1"
  shift
  local log="$logs/$name.log"
  local start=$SECONDS
  if "$@" > "$log" 2>&1; then
    echo "passed  $((SECONDS - start))s  $name"
    return
  fi

  touch "$logs/failed"
  echo "FAILED  $((SECONDS - start))s  $name: $log"
  tail -n 40 "$log"
  return 1
}

end() {
  wait
  if [[ -e "$logs/failed" ]]; then
    echo "FAILED in ${SECONDS}s"
    exit 1
  fi
}

run_first() {
  run "$@" || end
}

project_name() {
  basename "src/cs/$1"/*.csproj .csproj
}

run_first "Cook for Metal" dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs
run_first "Cook without a GPU" dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs --gpu-api None
run_first "Build in Debug" env CI=true dotnet build src/cs
run_first "Build in Release" env CI=true dotnet build src/cs -c Release

run "Test in Debug" dotnet test --project src/cs --no-build &
run "Test in Release" dotnet test --project src/cs --no-build -c Release &

for game in $games; do
  name=$(project_name "$game")
  run_first "Build $name without a GPU" dotnet build "src/cs/$game" -c Release -p:GpuApi=None
  run_first "Build $name with Zero C# without a GPU" dotnet build "src/cs/$game" -c Release -p:IsZeroCSharp=true -p:GpuApi=None
done
run_first "Build Examples.Triangle with Zero C# in Debug" dotnet build src/cs/examples/Triangle -c Debug -p:IsZeroCSharp=true -p:GpuApi=None
end

for test in play stop; do
  for game in $games; do
    name=$(project_name "$game")
    run "$test $name" ".github/scripts/$test-test.sh" "$name" dotnet "artifacts/bin/$name/release/$name.dll" &
    run "$test $name with Zero C#" ".github/scripts/$test-test.sh" "$name" "artifacts/zero-cs/bin/$name/release/$name" &
  done
  run "$test Examples.Triangle with Zero C# in Debug" ".github/scripts/$test-test.sh" Examples.Triangle artifacts/zero-cs/bin/Examples.Triangle/debug/Examples.Triangle &
  end
done

for game in $games; do
  run_first "Build $(project_name "$game") with Zero C# for Metal" dotnet build "src/cs/$game" -c Release -p:IsZeroCSharp=true -p:GpuApi=Metal
done

if [[ "$has_browser" == "true" ]]; then
  run_first "Publish Games.ArenaOS for a browser without a GPU" dotnet publish src/cs/games/ArenaOS -p:ZeroTarget=wasm -p:GpuApi=None
  run_first "play Games.ArenaOS with WebAssembly" .github/scripts/play-wasm-test.sh Games.ArenaOS "$publish/Games.ArenaOS/release"
  run_first "Publish Games.ArenaOS for a browser" dotnet publish src/cs/games/ArenaOS -p:ZeroTarget=wasm
  run_first "Publish Examples.Triangle for a browser" dotnet publish src/cs/examples/Triangle -p:ZeroTarget=wasm
  run_first "Build BrowserPlay" dotnet build "$browser_play"
  run "play Games.ArenaOS in Chrome" dotnet "$browser_play" "$chrome" "$publish/Games.ArenaOS/release" "$logs/arenaos.png" --hold KeyD &
  run "play Examples.Triangle in Chrome" dotnet "$browser_play" "$chrome" "$publish/Examples.Triangle/release" "$logs/triangle.png" &
  end
fi

echo "Everything passed in ${SECONDS}s. The logs are in $logs."
