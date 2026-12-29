"""Copy one complete isolated Quick save before stop removes its scratch root."""
import hashlib
import json
from pathlib import Path
import re
import shutil
import sys

run = Path(__file__).resolve().parent
if len(sys.argv) not in (3, 4):
    raise SystemExit("usage: archive.py LABEL START_RECEIPT [GAME_ID]")
label, receipt_name = sys.argv[1:3]
if not re.fullmatch(r"[A-Za-z][A-Za-z0-9_-]{0,63}", label):
    raise SystemExit("Use a short archive label")
receipt_path = (run / receipt_name).resolve()
if receipt_path.parent != run:
    raise SystemExit("Use a start or fork receipt saved in this run directory")
raw = json.loads(receipt_path.read_text())
receipt = raw.get("data", {}).get("result", raw)
root = Path(receipt["root"]).resolve(strict=True)
token = receipt["token"]
if not re.fullmatch(r"[0-9a-f]{32}", token) or root.name != token or root.parent.name != "coo-native-save-audits":
    raise SystemExit("Start receipt does not identify an isolated save root")
candidates = [
    path for path in root.iterdir()
    if path.is_dir() and not path.is_symlink()
    and re.fullmatch(r"[0-9a-f]{32}", path.name)
    and (path / "Quick.sav.gz").is_file()
    and (path / "Quick.json").is_file()
]
if len(sys.argv) == 4:
    candidates = [path for path in candidates if path.name == sys.argv[3]]
if len(candidates) != 1:
    raise SystemExit(f"Expected one matching saved game under {root}, got {len(candidates)}")
source = candidates[0]
files = [source / name for name in ("Quick.json", "Quick.sav.gz", "Quick.json.bak", "Quick.sav.gz.bak")]
files = [path for path in files if path.is_file() and not path.is_symlink()]
if not {"Quick.json", "Quick.sav.gz"} <= {path.name for path in files}:
    raise SystemExit("Required native files are absent")
inventory = {path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in files}
target = run / "archives" / label / source.name
if target.parent.exists():
    raise SystemExit(f"Archive label already exists: {label}")
target.mkdir(parents=True)
for original in files:
    shutil.copy2(original, target / original.name)
for filename, digest in inventory.items():
    if digest != hashlib.sha256((source / filename).read_bytes()).hexdigest():
        raise SystemExit(f"Source changed during archive: {filename}")
    if digest != hashlib.sha256((target / filename).read_bytes()).hexdigest():
        raise SystemExit(f"Archive copy mismatch: {filename}")
result = {"source": str(source), "archive": str(target), "game": source.name, "files": inventory}
(target.parent / "receipt.json").write_text(json.dumps(result, indent=2) + "\n")
print(json.dumps(result, indent=2))
