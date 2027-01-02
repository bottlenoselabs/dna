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
for button in "Key W" "GamepadButton 1 West" "GamepadButton 1 North" "Key A" "Key D" "MouseButton Left" "GamepadButton 1 RightTrigger"; do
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

paused=$'121 KeyDown Grave\n121 KeyDown P\n122 KeyUp Grave\n122 KeyUp P'
resumed=$'201 KeyDown Grave\n202 KeyUp Grave'
play "$paused"$'\n'"$resumed" "$folder/none" "$@"
for button in "Key W" "GamepadButton 1 West" "GamepadButton 1 North" "Key A" "Key D" "MouseButton Left" "GamepadButton 1 RightTrigger"; do
  read -r kind which <<< "$button"
  play "121 ${kind}Down $which"$'\n'"121 ${kind}Up $which"$'\n'"$paused"$'\n'"$resumed" "$folder/quick" "$@"
  check_same "$folder/none" "$folder/quick" "a quick press of $which right before the game was paused counted when it resumed."
done

play "121 KeyDown D"$'\n'"$paused"$'\n'"$resumed" "$folder/held" "$@"
if cmp -s "$folder/none" "$folder/held"; then
  echo "::error::$name: holding D since the pause did nothing when the game resumed."
  status=1
fi

menu_opened=$'121 KeyDown Escape\n122 KeyUp Escape'
menu_closed=$'181 KeyDown Escape\n182 KeyUp Escape'
play "$menu_opened"$'\n'"$menu_closed" "$folder/none" "$@"
play "$menu_opened"$'\n'"150 KeyDown W"$'\n'"152 KeyUp W"$'\n'"$menu_closed" "$folder/in-menu" "$@"
check_same "$folder/none" "$folder/in-menu" "W pressed in the pause menu counted when the game resumed."

play "101 KeyDown D"$'\n'"$menu_opened"$'\n'"$menu_closed" "$folder/held" "$@"
play "101 KeyDown D"$'\n'"121 KeyUp D"$'\n'"$menu_opened"$'\n'"$menu_closed" "$folder/released" "$@"
if cmp -s "$folder/none" "$folder/released"; then
  echo "::error::$name: holding D before the pause menu did nothing, so this test can't tell whether the menu releases it."
  status=1
fi

check_same "$folder/released" "$folder/held" "D was still held after the pause menu, which releases everything."

press() {
  printf '%s KeyDown %s\n%s KeyUp %s\n' "$1" "$2" "$(($1 + 1))" "$2"
}

jump_row="$(press 21 Escape; press 31 DownArrow; press 41 Enter; press 51 E; press 61 E; press 71 DownArrow; press 81 DownArrow; press 91 Enter)"
menu_left="$(press 111 Escape; press 121 Escape)"
play "$jump_row"$'\n'"$(press 101 Escape)"$'\n'"$menu_left"$'\n'"$(press 181 W)" "$folder/none" "$@"
play "$jump_row"$'\n'"$(press 101 Space)"$'\n'"$menu_left"$'\n'"$(press 181 Space)" "$folder/changed" "$@"
check_same "$folder/none" "$folder/changed" "Space didn't jump after the player chose it in the settings."
play "$jump_row"$'\n'"$(press 101 Space)"$'\n'"$menu_left"$'\n'"$(press 181 W)" "$folder/last" "$@"
if cmp -s "$folder/none" "$folder/last"; then
  echo "::error::$name: W still jumped after the player chose Space in the settings."
  status=1
fi

keyboard_last=$'101 GamepadButtonDown 1 West\n102 GamepadButtonUp 1 West\n121 KeyDown W\n122 KeyUp W'
play "$keyboard_last" "$folder/none" "$@"
play "$keyboard_last"$'\n'"141 GamepadRemoved 1" "$folder/removed" "$@"
check_same "$folder/none" "$folder/removed" "removing a gamepad paused the game for a player who had changed to the keyboard."
play $'101 GamepadButtonDown 1 West\n102 GamepadButtonUp 1 West' "$folder/none" "$@"
play $'101 GamepadButtonDown 1 West\n102 GamepadButtonUp 1 West\n141 GamepadRemoved 1' "$folder/removed" "$@"
if cmp -s "$folder/none" "$folder/removed"; then
  echo "::error::$name: removing the gamepad that was used last didn't pause the game."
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
