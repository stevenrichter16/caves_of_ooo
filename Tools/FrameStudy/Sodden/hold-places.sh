#!/bin/bash
# Make two takes of the same inhabited places possible. Outfit variants
# follow the ID in the save and may differ on a new visit in a new life.
set -euo pipefail
cd "$(dirname "$0")"
out=$1
mkdir "$out"
cp neighbors.tsv "$out/settle.tsv"
printf 'stave\t17.7.0\t40\t12\t4310\t[________\t10\t18\n' >>"$out/settle.tsv"
printf 'reload\t17.7.0\t40\t12\t4310\t]________\t10\t18\n' >"$out/return.tsv"
cat neighbors.tsv >>"$out/return.tsv"
