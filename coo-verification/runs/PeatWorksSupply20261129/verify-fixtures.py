"""Read and verify prior Peat Works archives without opening or copying a save."""
import hashlib
import json
from pathlib import Path

runs = Path(__file__).resolve().parents[1]
checkpoints = {
    "settled-earned-cargo": ("PeatWorksOpenedCrossing20261129", "SouthApproachCleared"),
    "north-pickup-layout": ("PeatWorksOpenedCrossing20261129", "NorthLayout"),
    "both-pools-intact": ("PeatWorksBuyerRoute20261129", "IntactOpen"),
    "east-pool-drained": ("PeatWorksBuyerRoute20261129", "FloodCleared"),
    "earned-still-before-mire": ("PeatWorksWildOrder20261129", "WildOriginalStill"),
    "earned-stocked-middle-shed": ("PeatWorksWildOrder20261129", "WildStocked"),
}
receipts = {}
for description, (name, checkpoint) in checkpoints.items():
    receipt_path = runs / name / "archives" / checkpoint / "receipt.json"
    receipt = json.loads(receipt_path.read_text())
    archive = Path(receipt["archive"]).resolve(strict=True)
    assert archive == receipt_path.parent / receipt["game"], archive
    for filename, expected in receipt["files"].items():
        with (archive / filename).open("rb") as stream:
            assert hashlib.file_digest(stream, "sha256").hexdigest() == expected, filename
    metadata = json.loads((archive / "Quick.json").read_text())
    assert metadata["ActiveZoneID"] == "Overworld.17.7.0" and metadata["GameID"] == receipt["game"], metadata
    receipts[description] = {"receipt": str(receipt_path), "tick": metadata["Turn"], "hp": metadata["HPSummary"],
                             "verifiedFiles": len(receipt["files"])}
print(json.dumps(receipts, indent=2))
