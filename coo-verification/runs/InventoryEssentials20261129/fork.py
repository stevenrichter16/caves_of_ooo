"""Start a private copy of a prior branch. The operator chooses Continue."""
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile

run = Path(__file__).resolve().parent
if len(sys.argv) != 2 or not re.fullmatch(r"[A-Za-z][A-Za-z0-9_-]{0,63}", sys.argv[1]):
    raise SystemExit("usage: fork.py ARCHIVE_LABEL")
label = sys.argv[1]
archive_root = (run if label == 'RoastedNow' else Path('/Users/steven/coo-verification/runs/PerchFieldCook20261127')) / 'archives'
receipt_dir = (archive_root / label).resolve(strict=True)
receipt = json.loads((receipt_dir / "receipt.json").read_text())
source = Path(receipt["archive"]).resolve(strict=True)
if source.parent != receipt_dir or source.parent.parent != archive_root:
    raise SystemExit("Archive path leaves the Perch run")
for name, digest in receipt["files"].items():
    if name not in ("Quick.json", "Quick.sav.gz", "Quick.json.bak", "Quick.sav.gz.bak"):
        raise SystemExit(f"Unexpected save artifact: {name}")
    if digest != hashlib.sha256((source / name).read_bytes()).hexdigest():
        raise SystemExit(f"Archive checksum mismatch: {name}")
template = (run / "fork-template.cs").read_text()
with tempfile.NamedTemporaryFile(mode="w", dir=run, suffix=".cs") as code:
    code.write(template.replace("CHECKPOINT_PATH", json.dumps(str(source))))
    code.flush()
    subprocess.run([sys.executable, str(run / "native.py"), code.name], check=True)
