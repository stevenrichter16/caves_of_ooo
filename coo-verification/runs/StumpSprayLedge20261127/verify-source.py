"""Read the unchanged historical originals and the private start copy."""
import hashlib
import json
from pathlib import Path
import sys

run = Path(__file__).resolve().parent
receipt = json.loads((run / "stable-original-pin.json").read_text())
results = {}
for key in ("source", "archive"):
    directory = Path(receipt[key])
    matches = {
        name: hashlib.sha256((directory / name).read_bytes()).hexdigest() == pinned
        for name, pinned in receipt["files"].items()
    }
    results[key] = matches
print(json.dumps(results, indent=2))
if not all(all(group.values()) for group in results.values()):
    sys.exit(1)
