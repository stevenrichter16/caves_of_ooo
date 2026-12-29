set -eu
w="$(dirname "$0")"
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
if [ "$1" != final ];then bash "$w/mirror.sh" "$w";fi
bash "$w/check.sh" "$1" "$(cat "$w/combined")" >"$w/$1-brief" 2>&1||:
head -7 "$w/$1-brief"|cut -c1-168
test -f "$w/$1.xml"
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$w/build.sh" "$1"
