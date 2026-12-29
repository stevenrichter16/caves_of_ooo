S=/private/tmp/claude-501/-Users-steven-caves-of-ooo/25f5aada-b900-417a-98cd-2a1d350c09e5/scratchpad; N=/Users/steven/coo-verification/clone; cd $N
for i in $(seq 1 900); do grep -q "feat(release): B.4 " $S/b4-commit.log 2>/dev/null && break; sleep 10; done
grep -q "feat(release): B.4 " $S/b4-commit.log || { echo "### ABORT B.4 not committed"; exit 0; }
summ(){ python3 - "$1" <<'PYX'
import sys,json; r=json.load(open(f'/Users/steven/coo-verification/clone/Docs/Verification/VoxelWorld/{sys.argv[1]}/receipt.json')); x=r.get('results') or {}
print(sys.argv[1],'SUMMARY',{k:x.get(k) for k in ('total','passed','failed')}, 'compileErrors '+str(len(r['compileErrors'])) if r.get('compileErrors') else '')
for f in (r.get('failures') or [])[:16]: print('  FAIL:', str(f)[:260])
PYX
}
clean(){ [ -f Docs/Verification/VoxelWorld/$1/unity.log.gz ] && rm -f Docs/Verification/VoxelWorld/$1/unity.log; true; }
bash $S/clone-guard.sh || exit 0
cp $S/b5/tests/* $N/Assets/Tests/EditMode/Gameplay/World/
echo "### B.5 ADV $(date -u)"; python3 Tools/VoxelWorld/run_editmode.py B5-adv --filter 'BreadthAdversarialTests' > $S/b5-adv.log 2>&1; grep -o "error CS[0-9]*: [^\"]*" $S/b5-adv.log | sort -u | head -5; summ B5-adv; clean B5-adv
summ B5-adv | grep -q "'failed': '0'" || { echo "### ABORT adversarial findings"; exit 0; }
bash $S/clone-guard.sh || exit 0
echo "### B.5 FULL $(date -u)"; python3 Tools/VoxelWorld/run_editmode.py B5-full > $S/b5-full.log 2>&1; summ B5-full; clean B5-full
summ B5-full | grep -q "'failed': '0'" || { echo "### ABORT full"; exit 0; }
echo "### DONE $(date -u)"
