S=/private/tmp/claude-501/-Users-steven-caves-of-ooo/25f5aada-b900-417a-98cd-2a1d350c09e5/scratchpad
for i in $(seq 1 1400); do grep -qE "^### (DONE|ABORT)" $S/b5-chain.log 2>/dev/null && break; sleep 10; done
grep -q "^### DONE" $S/b5-chain.log || { echo "### ABORT chain did not finish"; exit 0; }
python3 $S/b-fill.py b5 B5-adv B5-adv B5-full B4-full "RED_NOTE=n/a, tests-only sweep; first run all green" "REVIEW_DOC=$(cat $S/b5-review-doc.txt)" "REVIEW_MSG=$(cat $S/b5-review-msg.txt)" || { echo "### ABORT fill"; exit 0; }
DOCFILE=Docs/BREADTH-PASS.md bash $S/doc-commit.sh B5 $S/b5-chain.log $S/b5-files.sh $S/b5-doc-section.filled.md $S/b5-commit.filled.txt "$(cat $S/b5-old.txt)" "$(cat $S/b5-new.txt)" "$(cat $S/b5-marker.txt)" B5-adv B5-full
