set -eu
set -o pipefail
z=$1
note=$2
git fetch --quiet origin main
LC_ALL=C sort "$z/all"|cmp - <(git diff --cached --name-only|LC_ALL=C sort)
test "$(git branch --show-current)" = main
test "$(git rev-parse HEAD)" = "$(git rev-parse origin/main)"
cl=$HOME/coo-verification/clone4
while read -r f;do cmp "$z/last/$f" "$f";cmp "$cl/$f" "$f";done < "$z/owned"
python3 "$z/recheck.py"
git add -- $(cat "$z/all")
git diff --cached --check
git diff --cached --name-only|LC_ALL=C sort > "$z/staged"
LC_ALL=C sort "$z/all"|cmp - "$z/staged"
git diff --cached --stat|tail -6
git commit -m "$note" -- $(cat "$z/all") >"$z/commit.log"
head -2 "$z/commit.log"
git push origin HEAD:main
sha=$(git rev-parse HEAD);remote=$(git ls-remote origin refs/heads/main|cut -f1)
test "$sha" = "$remote";echo "$sha"|tee "$z/pushed-commit"
git status --short -- $(cat "$z/all")
