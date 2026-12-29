#!/bin/bash
set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
while read -r f; do
  if ! cmp -s "$f" "$n/$f"; then
    if test -e "$n/$f" && ! git show "HEAD:$f" 2>/dev/null |cmp -s - "$n/$f" && ! (test -f "$1/last/$f" && cmp -s "$1/last/$f" "$n/$f"); then
      echo "Check foreign clone contents in $f";exit 1
    fi
    cp "$f" "$n/$f"
  fi
  mkdir -p "$1/last/$(dirname "$f")"; cp "$f" "$1/last/$f"
  cmp "$f" "$n/$f"
done < "$1/owned"
