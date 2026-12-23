"""Maintain the original endpoints, keeping both W1 segments outside any pair."""

from player_sim.storage import checked_id, read, require, rows

from . import operations, plan, viewer
from .inherit import reviewed

_core = reviewed("evaluation")
change, crops, state, activity, primary, timing = (
    _core.change,
    _core.crops,
    _core.state,
    _core.activity,
    _core.primary,
    _core.timing,
)


def __getattr__(name):
    return getattr(_core, name)


def comparison(book, readings, counts):
    st = book.store
    index = viewer.launch_index(st)
    has_images = any(row["kind"] == "stimuli" for row in st.journal("assignments").items)
    info = read(st.home / "records/stimuli.json")["details"] if has_images else {}
    silent = {
        s.id: viewer.result(book, s)["result"].get("action")
        for s in plan.SLOTS
        if s.role == "notice" and s.id in book.receipts
    }
    menu = {}
    if "context" in info.get("change", {}) and not info["change"]["context"].get("missing"):
        run = index["cue"]
        mark = read(run / "record.json")["setup"]["marks"]["context"]
        directory = (
            run / "investigator" / checked_id(rows(run / "launches.jsonl")[0]["info"]["launch"])
        )
        menu = state(directory, mark)[1]
    arms = {}
    for jobs in operations.UNITS.values():
        for job in jobs:
            if not job.playing:
                continue
            arm = arms[job.name] = dict(
                assigned=job.calls, origin=job.scenario, run=False, matched=False, steps=[]
            )
            if job.name in index:
                run = index[job.name]
                record = read(run / "record.json")
                evidence = counts["runs"][job.name]
                result = activity(run)
                require(
                    len(result["steps"]) == evidence["delivered"], "unexplained player delivery"
                )
                arm.update(
                    result,
                    run=True,
                    matched=record["match"]["matched"],
                    match=record["match"],
                    exit=record["played"],
                    available=record["setup"]["available"],
                    seed=read(run / "manifest.json")["world"],
                )
            if job.calls == 100:
                arm["endpoint"] = primary(job.scenario, arm["matched"], arm["steps"])
    pairs = {
        "w1": dict(full=None, limited=None, difference=None, reason="earlier unmatched opening")
    }
    arms[operations.TAIL.name]["endpoint"] = dict(
        status="reconstructed segment only", value=None, step=None
    )
    for w in ("w2",):
        full, limited = (arms[w + "-" + k]["endpoint"]["value"] for k in ("full", "limited"))
        pairs[w] = dict(
            full=full,
            limited=limited,
            difference=None if None in (full, limited) else full - limited,
        )
    # Replayed dialogue keys are neither fresh timing trials nor model decisions.
    reference = counts["runs"].get(operations.TAIL.name, {})
    copied = [v for v in reference.get("dialogue", []) if v["scripted"]]
    fresh = dict(counts["runs"])
    if reference:
        fresh[operations.TAIL.name] = dict(
            reference, dialogue=[v for v in reference["dialogue"] if not v["scripted"]]
        )
    return dict(
        version=1,
        reconstruction_dialogue=copied,
        change=change(readings["answers"], silent, menu),
        crops=crops(readings["answers"], info.get("crops", {})),
        arms=arms,
        paired_full_minus_limited=pairs,
        dialogue=timing(dict(counts, runs=fresh)),
        motion=info.get("change", {}),
    )


def report(stats):
    body = _core.report(stats).decode().replace("# Starter A", "# Starter B completion", 1)
    return (
        body
        + "\nW1 full and the earlier limited segment are in the closed B review. The reconstruction cannot supply an opening or pair. Service gaps and replayed keys do not count as spontaneous behavior.\n"
    ).encode()
