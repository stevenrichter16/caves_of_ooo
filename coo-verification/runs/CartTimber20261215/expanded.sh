set -eu
d="$1"
c="$HOME/coo-verification/clone4"
test ! -e "$c/Temp/UnityLockfile"
bash "$d/mirror.sh" "$d"
head -3 "$d/owned" |while read -r f;do
 cmp "$d/last/$f" "$c/$f"
 git show "HEAD:$f" > "$d/previous-source"
 cp "$d/previous-source" "$c/$f"
done
bash "$d/check.sh" expanded-red '(ConnectedTimberPalletTests|CartHarnessTests)' > "$d/expanded-red-brief" 2>&1 || :
head -1 "$d/expanded-red-brief"
test -s "$d/expanded-red.xml"
bash "$d/verifyrev.sh" final "$(cat "$d/regression")" build
