"""Optional local audit of retained disposable exports, without launching a process."""

from pathlib import Path

from . import build, isolation_review
from .storage import (
    ROOT,
    canonical,
    checked_id,
    digest,
    file_hash,
    read,
    require,
    rows,
    safe,
    tree_hash,
)

# Derived independently from git archive of Assets/Scripts at the pinned revision.
SCRIPTS = {
    "e7eeaf9f8b47b130c1f19697be3c66efb5d3509d": "1749712c706d4e4dbc7d861915784dbc9977a474a4498a1a73c9fb0d994df443"
}


def scripts(folder, driver=False):
    root = safe(folder / "Assets/Scripts")
    files = {
        p.relative_to(root).as_posix(): file_hash(p)
        for p in root.rglob("*")
        if p.suffix in (".cs", ".asmdef", ".asmref")
    }
    if driver:
        require(
            files.pop("SimulatorDriver.cs", None)
            == file_hash(build.HELPERS / "SimulatorDriver.cs"),
            "unexpected build-only driver",
        )
    return len(files), digest(canonical(files))


def inspect(descriptor, cfg, checked):
    token = checked_id(descriptor["bundle"].removeprefix(build.PREFIX))
    product = "PlayerSim" + token
    app = Path(descriptor["app"])
    directory = app.parent.parent
    require(
        directory.parent == ROOT
        and directory.name.startswith(("iso-", "build-"))
        and app == directory / token / (product + ".app")
        and descriptor["product"] == product
        and descriptor["bundle"] == build.PREFIX + token
        and descriptor["game"] == cfg["game"]
        and descriptor["launcher"] == build.fingerprint(cfg),
        "unexpected build location or identity",
    )
    safe(app)
    require(
        read(app.parent / "build.json") == descriptor
        and tree_hash(app) == descriptor["sha256"]
        and file_hash(directory / "background.dylib") == descriptor["background"]
        and file_hash(directory / "hid.dylib") == descriptor["hid"],
        "build bytes differ from the launch record",
    )
    build.binary(app, descriptor["bundle"], product)
    log = safe(app.parent / "build.log").read_text(errors="replace")
    require(
        f"SIM_RESULT {descriptor['bundle']} Succeeded errors=0 " in log, "missing build success"
    )
    if directory not in checked:
        count, sha = scripts(directory / "source")
        require(
            sha == SCRIPTS.get(cfg["game"])
            and scripts(directory / "clone", driver=True) == (count, sha),
            "runtime scripts differ from the pinned game",
        )
        checked[directory] = count
    return dict(
        bundle=descriptor["bundle"],
        app_sha256=descriptor["sha256"],
        scripts=checked[directory],
        scripts_sha256=SCRIPTS[cfg["game"]],
    )


def review(cfg, campaign=None):
    proof = isolation_review.reference(cfg, campaign)
    ledger = Path(proof["ledger"])
    targets = {}
    for item in rows(ledger):
        run = ledger.parent / checked_id(item["run"])
        desc = rows(run / "launches.jsonl")[0]["build"]
        require(targets.setdefault(item["label"], desc) == desc, "cold build changed")
    skipped = []
    if campaign:
        parent = safe(ROOT / checked_id(campaign))
        roster = rows(parent / "roster.jsonl")
        outcomes = {r["run"]: r["exit"] for r in rows(parent / "outcomes.jsonl")}
        require(
            roster and set(outcomes) == {r["run"] for r in roster}, "missing or active campaign"
        )
        for item in roster:
            run = parent / checked_id(item["run"])
            manifest = read(run / "manifest.json")
            require(
                manifest["run"] == run.name
                and manifest["exit"] == outcomes[run.name]
                and manifest["isolation"] == item["isolation"] == proof["sha256"],
                "campaign and proof differ",
            )
            if "build" not in manifest:
                require(not rows(run / "launches.jsonl"), "unaccounted launch")
                skipped.append(run.name)
                continue
            starts = [e for e in rows(run / "launches.jsonl") if e["event"] == "start"]
            require(all(e["build"] == manifest["build"] for e in starts), "launch and build differ")
            require(run.name not in targets, "duplicate build entry")
            targets[run.name] = manifest["build"]
    require(len({d["bundle"] for d in targets.values()}) == len(targets), "shared build domain")
    checked = {}
    results = {name: inspect(desc, cfg, checked) for name, desc in targets.items()}
    return dict(game=cfg["game"], builds=results, exports=len(checked), without_build=skipped)
