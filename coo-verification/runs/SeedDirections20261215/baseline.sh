#!/bin/bash
set -euo pipefail
d=$1
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
test "$(git rev-parse --short=9 HEAD)" = f61e9d94a
while read -r f;do
 cmp "$d/last/$f" "$n/$f"
 git show "HEAD:$f" > "$n/$f"
done < "$d/base-owned"
while read -r f;do git show "HEAD:$f"|cmp - "$n/$f";done < "$d/related"
bash "$d/check.sh" prior-head "$(cat "$d/baseline-filter")"
