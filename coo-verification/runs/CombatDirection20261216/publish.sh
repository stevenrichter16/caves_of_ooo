#!/bin/bash
set -eu
k="$1";msg="$2"
git fetch origin main
test "$(git rev-parse HEAD)" = "$(git rev-parse origin/main)"
git diff --cached --quiet
git add --pathspec-from-file="$k/commit-files"
git diff --cached --check
python3 - "$k/commit-files" <<'PY'
import sys,subprocess
from pathlib import Path
a=set(Path(sys.argv[1]).read_text().splitlines());b=set(subprocess.check_output(['git','diff','--cached','--no-renames','--name-only']).decode().splitlines());assert a==b,(a-b,b-a)
PY
git commit -m "$msg"
git push origin HEAD:main
test "$(git rev-parse HEAD)" = "$(git ls-remote origin refs/heads/main | cut -f1)"
git rev-parse HEAD > "$k/pushed-commit"
