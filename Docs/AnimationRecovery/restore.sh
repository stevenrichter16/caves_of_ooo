#!/usr/bin/env bash
# Run from a Caves of Ooo Git working tree. The optional argument is a parent directory.
set -euo pipefail
inventory="$(cd "$(dirname "$0")" && pwd)/Files.tsv"
test -r "$inventory" || { echo "Keep Files.tsv alongside restore.sh" >&2; exit 1; }
base=${1:-../animation-recovery}
mkdir -p "$base"
base=$(cd "$base" && pwd)
cd "$(git rev-parse --show-toplevel)"
reviews=5de3683f557596cdaa0c382e420ca7cd969edff5
frames=ad8b4f0a7444072e059804c898fba850165624b5
lighting=8a3de0e020f877073b46093e8bad64055df776d6
for snapshot in "$reviews" "$frames" "$lighting"; do
    if ! git cat-file -e "$snapshot^{commit}" 2>/dev/null; then
        git fetch origin refs/heads/archive/animation-reviews \
            refs/heads/archive/spell-animation-frames refs/heads/feature/grovelands-lighting
        break
    fi
done
out=$(mktemp -d "$base/session.XXXXXXXX")
printf 'Restoring into %s\n' "$out"
mkdir "$out/review" "$out/spell-frames"
git archive --format=tar "$reviews" -- \
    Docs/Verification/WorldVisualPass Docs/Verification/SpellFx Docs/Verification/StarterSpell3D \
    ArtSource/StarterSpell3D/renders ArtSource/StarterSpell3D/revisions \
    Docs/Verification/SeasonalWorld Docs/Verification/StatusAfflictions20261129 \
    Docs/Verification/CombatMomentum | tar -xf - -C "$out/review"
git archive --format=tar "$frames" -- Docs/Verification/StarterSpell3D/Integration/NativeAudit \
    | tar -xf - -C "$out/spell-frames"
git archive --format=tar "$lighting" -- Docs/Verification/WorldVisualPass/Grovelands/Lighting \
    | tar -xf - -C "$out/review"

# Check the bytes actually written, including archived supporting material in the inventory.
# Keep raw frames separate because the review snapshot has its own NativeAudit metadata.
awk -F '\t' '
    $1 == "archive/animation-reviews" && $5 ~ /^(Docs|ArtSource)\// {print $3 "\treview/" $5}
    $1 == "archive/spell-animation-frames" {print $3 "\tspell-frames/" $5}
    $1 == "feature/grovelands-lighting" && $5 ~ /^Docs\// {print $3 "\treview/" $5}
' "$inventory" > "$out/Media.tsv"
test "$(wc -l < "$out/Media.tsv")" -eq 3969
test "$(grep -Eic '\.(mp4|gif)$' "$out/Media.tsv")" -eq 824
test "$(grep -c 'spell-frames/' "$out/Media.tsv")" -eq 1627
cut -f1 "$out/Media.tsv" > "$out/expected"
cut -f2- "$out/Media.tsv" | while IFS= read -r path; do
    printf '%s/%s\n' "$out" "$path"
done | git hash-object --no-filters --stdin-paths > "$out/actual"
diff -u "$out/expected" "$out/actual"
rm "$out/expected" "$out/actual"
echo "Verified 3,969 files including all 824 recordings and 1,627 raw spell frames."
