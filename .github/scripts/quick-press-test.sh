#!/usr/bin/env bash
set -uo pipefail

name="$1"
shift

half_a_step_seconds=0.0083334
two_steps_seconds=0.0333334
frame_seconds=$half_a_step_seconds
folder=$(mktemp -d)
trap 'rm -rf "$folder"' EXIT
status=0

play() {
  local events="$1"
  local recording="$2"
  shift 2
  printf '1 MouseMove 1000 300 0 0\n%s\n360 Time %s\n' "$events" "$frame_seconds" > "$folder/input.txt"
  if ! "$@" --no-window --frame-time "$frame_seconds" --replay-input "$folder/input.txt" --record-input "$folder/recording.txt" > "$folder/output.txt" 2>&1; then
    echo "::error::$name couldn't play: $(cat "$folder/output.txt")"
    exit 1
  fi

  grep " State " "$folder/recording.txt" > "$recording"
  if [[ "$(wc -l < "$recording")" -ne 360 ]]; then
    echo "::error::$name didn't record its state in each of the 360 frames."
    exit 1
  fi
}

check_same() {
  if ! cmp -s "$1" "$2"; then
    echo "::error::$name: $3"
    status=1
  fi
}

play "" "$folder/none" "$@"
for button in "Key W" "GamepadButton 1 West" "GamepadButton 1 North" "Key A" "Key D" "MouseButton Left"; do
  read -r kind which <<< "$button"
  play "121 ${kind}Down $which"$'\n'"121 ${kind}Up $which" "$folder/quick" "$@"
  play "121 ${kind}Down $which"$'\n'"123 ${kind}Up $which" "$folder/one-step" "$@"
  if cmp -s "$folder/none" "$folder/one-step"; then
    echo "::error::$name: holding $which for a step did nothing, so this test can't tell whether a quick press is lost."
    status=1
  fi

  play "121 ${kind}Down $which" "$folder/held" "$@"
  if cmp -s "$folder/held" "$folder/quick"; then
    echo "::error::$name: a quick press of $which never ended."
    status=1
  fi

  check_same "$folder/one-step" "$folder/quick" "a quick press of $which isn't the same as holding it for one step."
done

for button in "Key Space" "GamepadButton 1 South"; do
  read -r kind which <<< "$button"
  play "121 ${kind}Down $which" "$folder/held" "$@"
  check_same "$folder/none" "$folder/held" "$which did something, but it selects in menus, so a player who presses it when one opens would select by mistake."
done

play "121 KeyDown W" "$folder/held" "$@"
play "121 KeyDown W"$'\n'"131 GamepadButtonDown 1 West"$'\n'"141 GamepadButtonUp 1 West" "$folder/both" "$@"
check_same "$folder/held" "$folder/both" "letting go of West stopped the jump that W still holds."
play "121 KeyDown W"$'\n'"131 GamepadButtonDown 1 West"$'\n'"141 KeyUp W" "$folder/both" "$@"
check_same "$folder/held" "$folder/both" "letting go of W stopped the jump that West still holds."

press_key() {
  printf '%s KeyDown %s\n%s KeyUp %s' "$1" "$2" "$(($1 + 1))" "$2"
}

paused=$(press_key 121 Grave; echo; press_key 131 Enter; echo; press_key 141 Enter; echo; press_key 151 P; echo; press_key 161 Escape)
resumed=$(press_key 201 Grave)
play "$paused"$'\n'"$resumed" "$folder/none" "$@"
for button in "Key W" "GamepadButton 1 West" "GamepadButton 1 North" "Key A" "Key D" "MouseButton Left"; do
  read -r kind which <<< "$button"
  play "$paused"$'\n'"181 ${kind}Down $which"$'\n'"182 ${kind}Up $which"$'\n'"$resumed" "$folder/quick" "$@"
  check_same "$folder/none" "$folder/quick" "a quick press of $which while the game was paused counted when it resumed."
done

play "$paused"$'\n'"181 KeyDown D"$'\n'"$resumed" "$folder/held" "$@"
if cmp -s "$folder/none" "$folder/held"; then
  echo "::error::$name: holding D since the pause did nothing when the game resumed."
  status=1
fi

frame_seconds=$two_steps_seconds
play "61 KeyDown D"$'\n'"61 KeyUp D" "$folder/quick" "$@"
play "61 KeyDown D"$'\n'"62 KeyUp D" "$folder/two-steps" "$@"
if cmp -s "$folder/two-steps" "$folder/quick"; then
  echo "::error::$name: a quick press of D counted for each of a frame's two steps, not for one."
  status=1
fi

if [[ "$status" == "0" ]]; then
  echo "== $name: every quick press counted for one step, and for none while the game was paused."
fi

exit $status
