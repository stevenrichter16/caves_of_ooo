#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
r="$HOME/coo-verification/runs/CombatDrop20261216"
test ! -f "$n/Temp/UnityLockfile"
test ! -e "$r/prior.xml"
test "$(git rev-parse --short=9 HEAD)" = 9288fa630
test -s "$r/issue-filter"
mkdir -p "$r/control"
while read -r f; do
 cmp "$f" "$n/$f"
 cmp "$f" "$r/last/$f"
 mkdir -p "$r/control/$(dirname "$f")"
 git show "HEAD:$f" >"$r/control/$f"
done <"$r/owned"
revert_control(){
 test ! -f "$n/Temp/UnityLockfile"
 while read -r f; do
  if cmp -s "$r/control/$f" "$n/$f";then cp "$r/last/$f" "$n/$f";fi
  cmp "$r/last/$f" "$n/$f"
 done <"$r/owned"
}
trap revert_control EXIT
while read -r f; do cp "$r/control/$f" "$n/$f"; done <"$r/owned"
bash "$r/check.sh" prior "$(cat "$r/issue-filter")" >"$r/prior-summary" 2>&1 || :
test -s "$r/prior.xml"
revert_control
trap - EXIT
head -6 "$r/prior-summary" |cut -c1-170
bash "$r/check.sh" repeat "$(cat "$r/issue-filter")" >"$r/repeat-summary" 2>&1 || :
test -s "$r/repeat.xml"
head -6 "$r/repeat-summary" |cut -c1-170
