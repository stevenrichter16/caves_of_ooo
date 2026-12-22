"""Review all primary bytes before removing a single application. Preserve replay."""

from pathlib import Path

from player_sim import investigator, replay
from player_sim.storage import (
    atomic,
    canonical,
    checked_id,
    digest,
    file_hash,
    read,
    require,
    rows,
    safe,
)
from . import launcher, retire
from .budget import Ledger
from .launcher import CFG, VIEW, build, build_review
from .space import MIB


def script_map(folder):
    scripts = safe(folder / "Assets/Scripts")
    return {
        f.relative_to(scripts).as_posix(): file_hash(f)
        for f in scripts.rglob("*")
        if f.suffix in (".cs", ".asmref", ".asmdef")
    }


def inspect(store, key, launches, intact):
    folder, spec = retire.registered(store, key)
    descs = {d["build"]["bundle"]: d["build"] for d in launches}
    require(
        len(launches) == (5 if key == "isolation" else 1)
        and sorted(descs) == sorted(build.PREFIX + t for t in spec["tokens"])
        and all(d["build"] == descs[d["info"]["bundle"]] for d in launches),
        "unexpected build consumers",
    )
    result = folder / "inspection.json"
    links = [
        {k: d[k] for k in ("run", "info", "build", "pid", "executable", "resume")} for d in launches
    ]
    if intact:
        checked = {}
        inspected = [build_review.inspect(d, CFG, checked) for d in descs.values()]
        scripts = script_map(folder / "source")
        clone = script_map(folder / "clone")
        driver = clone.pop("SimulatorDriver.cs")
        require(clone == scripts, "script inventory mismatch")
        record = dict(
            links=links,
            scripts=scripts,
            driver=driver,
            review=inspected,
            plan=file_hash(folder / "retire.json"),
            logs={k: file_hash(Path(d["app"]).parent / "build.log") for k, d in descs.items()},
        )
        if not result.exists():
            atomic(result, record)
        require(read(result) == record, "build inspection changed")
    data = read(result)
    require(
        data["links"] == links
        and data["driver"] == file_hash(build.HELPERS / "SimulatorDriver.cs")
        and digest(canonical(data["scripts"])) == build_review.SCRIPTS[CFG["game"]]
        and data["plan"] == file_hash(folder / "retire.json")
        and len(data["review"]) == len(descs),
        "incomplete inspection",
    )
    for d, r in zip(descs.values(), data["review"], strict=True):
        parent = folder / checked_id(d["bundle"].split(".")[-1])
        require(
            d == read(parent / "build.json")
            and d["game"] == CFG["game"]
            and d["launcher"] == build.fingerprint(CFG)
            and data["logs"][d["bundle"]] == file_hash(parent / "build.log")
            and r
            == dict(
                bundle=d["bundle"],
                app_sha256=d["sha256"],
                scripts=len(data["scripts"]),
                scripts_sha256=build_review.SCRIPTS[CFG["game"]],
            ),
            "archived build evidence changed",
        )
    return file_hash(result)


def driver(run):
    data = investigator.sources(run)
    batches, terminal = replay.batches(run, VIEW)
    require(len(data) == len(batches) and terminal is None, "invalid delivery trace")
    start = rows(run / "launches.jsonl")[0]
    info = start["info"]
    require(
        info["muted"]
        and not info["batch"]
        and [info["width"], info["height"]] == list(VIEW)
        and info["root"] == str(build.domain_paths(info["bundle"])[0])
        and all(x["launch"] == info["launch"] for x in data.values()),
        "unexpected game domain",
    )
    return start, data, batches


def verify_unit(store, key, intact):
    store.validate(idle=True)
    log = store.journal("assignments")
    events = [
        e for e in log.items if e["data"].get("unit") == key and e["kind"] in ("opened", "closed")
    ]
    require([e["kind"] for e in events] == ["opened", "closed"], "assignment not closed")
    folder, _ = retire.registered(store, key)
    ledger = Ledger(store)
    if key == "isolation":
        launches, verified = launcher.audit_isolation()
        require(Path(verified["ledger"]).parent == folder, "unrelated isolation proof")
        for launch in launches:
            trial = folder / checked_id(launch["run"])
            checked = investigator.sources(trial)
            require(len(checked) == len(rows(trial / "investigator/receipts.jsonl")), "receipt gap")
    elif key == "diagnostic":
        from .diagnostic import audit

        launches, verified = audit(store)
    else:
        from .play import audit

        launches, verified = audit(store, key, ledger)
    require(events[1]["data"]["data"] == verified, "replay diverged from closure")
    inspected = inspect(store, key, launches, intact)
    return digest(canonical([inspected, verified, events]))


def open_unit(store, key):
    log = store.journal("assignments")
    require(
        not any(e["kind"] == "opened" and e["data"]["unit"] == key for e in log.items),
        "assignment already consumed",
    )
    from player_sim.storage import git

    log.write("opened", unit=key, revision=git("rev-parse", "HEAD"))


def close(store, space, key, summary):
    store.validate(idle=True)
    store.journal("assignments").write("closed", unit=key, data=summary)
    finish(store, space, key)


def finish(store, space, key):
    store.validate(idle=True)
    folder, _ = retire.registered(store, key)
    space.known.clear()
    before = space.check("before-retirement", 128 * MIB, announce=True)
    launcher.guard_workers(store, folder)
    launcher.guard_workers(store, store.home / "quarantine")

    def verify(intact):
        if not intact:
            launcher.guard_workers(store, store.home / "quarantine")
        return verify_unit(store, key, intact)

    retire.retire(store, key, verify)
    after = space.boundary("after-retirement")
    print("retired", key, "study byte delta", after - before, flush=True)


def check(store, key):
    return retire.audit(store, key, lambda intact: verify_unit(store, key, intact))
