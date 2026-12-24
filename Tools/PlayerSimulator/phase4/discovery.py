"""Investigator report. Never initialize a player from any of these results."""

from pathlib import Path

from player_sim.storage import REPO, file_hash, read, require

from . import rabbit, transfer, weather

RESULT = Path(__file__).with_name("rules-v1.json")
SEAL = "c3a6df156b980911d8e51e3a1dea628a6eece45da578c799a6ec73b5d30a3332"


def rules():
    require(file_hash(RESULT) == SEAL, "changed standalone results")
    results = read(RESULT)
    require(
        results["baseline"] == read(RESULT.with_name("game-v1.json"))["game"]
        and all(file_hash(REPO / name) == sha for name, sha in results["source"].items()),
        "different game or rule check",
    )
    return {
        "kind": results["kind"],
        "baseline": results["baseline"],
        "passed": len(results["passed"]),
        "failures": results["failures"],
        "names": [s for s in results["passed"] if s.startswith("Phase4")],
    }


def report():
    return {
        "live": False,
        "attempts": 0,
        "dispatches": 0,
        "rules": rules(),
        "rabbit": rabbit.report(),
        "rain": weather.report(),
        "transfer": transfer.report(),
    }
