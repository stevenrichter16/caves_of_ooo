set -eu
source Tools/CloneVerification/env.sh
d=$(coo_need_clone clone4)
while IFS= read -r f; do cp "$f" "$d/$f"; done < "$1"
