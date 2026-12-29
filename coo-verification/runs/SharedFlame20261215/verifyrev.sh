#!/bin/bash
set -eu
w="$(dirname "$0")"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$w/mirror.sh" "$w"
bash "$w/check.sh" "$1" "$2" >"$w/$1-brief" 2>&1 || :
head -14 "$w/$1-brief"|cut -c1-168
rg 'error CS' "$w/$1.log"|head -3||:
if grep -q "'failed': '0'" "$w/$1-brief" && test "${3:-}" = build;then bash "$w/build.sh" "$1";fi
