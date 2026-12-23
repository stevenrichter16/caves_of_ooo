"""Terminal reader for the first three diagnostic launches. The failed seal stays failed.

There is intentionally no launch entry point, comparison baseline replacement,
or path to finish the interrupted transaction. Only verified build products can
be retired. Every domain, script, sample and negative result stays in place.
"""

import time
from types import SimpleNamespace

from player_sim import investigator, replay, settlement
from player_sim.checkpoints import identity, verify_resume
from player_sim.storage import atomic, file_hash, read, require, rows, safe, tree_hash
from sixway import retire, space

from .. import domain, shutdown, watch
from . import engine, operations, store
from .runtime import launcher

ORIGINAL = "79bfe93edfb1323ca5c0f46871647599f8abd5c5"
PINNED = {
    "assignments": "a5110798dd049029ae9a587a05d7361fffd6291353373d574d1959b0978cca85",
    "capacity": "1bd7891dc9cef3734afe07ce38fd7b8b50bdcd0c42159ea206898b2f3aec0794",
    "stability": "8d394f2db9335f59b6251d9bd53d5a5180a50b2a4cc2f4e4327eb9662687b4de",
    "events": "3cfb2d896b1ed53d44675fb6337e384d0699959cc5a02d08231616972c488662",
}
BOUND = "ed3710432ebf7672e0b787fda21575d5fdb6d32274aca9d7060347984b39f4f4"
KEY = "isolation"
NAMES = ("1-A", "2-B", "3-A")


def anchor(st):
    st.validate(idle=True)
    cleanup = st.journal("cleanup")
    require(
        st.enrollment["revision"] == ORIGINAL
        and {k: st.journal(k).head for k in PINNED} == PINNED
        and st.journal("events").items[-1]["kind"] == "halt"
        and [r["kind"] for r in cleanup.items[:3]] == ["register", "created", "bound"]
        and domain.hashed(cleanup.items[2]) == BOUND,
        "unrecognized interrupted diagnostics",
    )
    return st.journal("stability").items


def fault(st):
    j = anchor(st)
    require(
        [x["kind"] for x in j] == ["reserve", "sealed", "checked"] * 2 + ["reserve"],
        "unexpected interruption",
    )
    sealed, original = shutdown.order_check(
        SimpleNamespace(items=j[:6]), [(KEY, n) for n in NAMES[:2]]
    )
    last = j[6]["data"]
    require(
        last["unit"] == KEY
        and last["protected"] == shutdown.fingerprint(sealed)
        and last["trials"][0]["app"] == original[0][1]["app"]
        and len(last["trials"]) == 1,
        "wrong interrupted return",
    )
    app = original[1][1]["app"]
    former = sealed[app["bundle"]]["state"]
    current = domain.read_domain(app)
    require(
        current["tree"] == former["tree"]
        and set(former["pref"]) == set(current["pref"])
        and [k for k in former["pref"] if former["pref"][k] != current["pref"][k]] == ["ctime"]
        and current["pref"]["ctime"] > former["pref"]["ctime"],
        "broader sibling change",
    )
    # Compare every field against the actual failed record. Preserve the only
    # non-equal field and its values. This comparison can never become a pass.
    return dict(
        failure="sealed ctime changed",
        before=former["pref"]["ctime"],
        after=current["pref"]["ctime"],
        mtime=current["pref"]["mtime"],
        status="rejected",
        prefix=len(original),
        incomplete=1,
    )


def inspect(st):
    failure = fault(st)
    folder, spec = engine.registered(st, KEY)
    apps = [read(folder / t / "build.json") for t in spec["tokens"]]
    domain.unique(apps)
    j = st.journal("stability").items
    partial = rows(folder / "results.jsonl")
    if engine.mac.isolation_key(launcher.CFG).exists():
        # A later, separately registered ABABA shares only the driver fingerprint.
        # Its proof must identify the fresh products, never this interrupted pair.
        extension = read(st.home / "continuation.json")
        records = store.Journal(st.home, "continued-cleanup", domain.hashed(extension))
        (fresh,) = [
            e["data"]["spec"]
            for e in records.items
            if e["kind"] == "register" and e["data"]["unit"] == KEY
        ]
        proof = engine.mac.require_isolated(launcher.CFG)
        require(
            extension["owner"] == fresh["owner"] == st.owner
            and not set(fresh["tokens"]) & set(spec["tokens"])
            and fresh["directory"] != folder.name
            and proof["ledger"] == str(st.home / fresh["directory"] / "results.jsonl"),
            "false diagnostic qualification",
        )
    require(
        len(partial) == 2
        and {p.parent.name for p in folder.glob("*/launches.jsonl")} == set(NAMES),
        "previous launch or false isolation claim",
    )
    starts = []
    retained = {}
    exited = []
    for n, name in enumerate(NAMES):
        run = folder / name
        app = apps[n % 2]
        (job,) = j[3 * n]["data"]["trials"]
        require(job["run"] == name and job["app"] == app, "fault chronology")
        receipt = watch.evidence(run, app)
        data = investigator.sources(run)
        steps = [["Enter", "Period", "F5"], ["DownArrow", "Enter", "Period", "F5"], ["C"]][n]
        require(
            [k for e in data.values() for k in e["keys"]] == steps and len(data) == len(steps) + 3,
            "inconsistent failed trial",
        )
        frames = [e for e in rows(run / "decisions.jsonl") if e["event"] == "driver_completed"]
        require(len(frames) == len(data), "missing image")
        for frame in frames:
            settlement.settled(data[frame["batch"]])
            replay.verified_view(run, frame, launcher.VIEW)
        last = data[len(data) - 1]
        require(
            last["game"] == last["lastGame"] == last["discovered"]
            and all(
                identity(data[i]) == identity(last) and not data[i]["pending"]
                for i in range(len(data) - 2, len(data) + 1)
            ),
            "invalid exit state",
        )
        start = rows(run / "launches.jsonl")[0]
        require(
            start["info"]["muted"] and not start["info"]["batch"], "not owned background player"
        )
        starts.append(start)
        root, path = domain.owner(app)
        state = domain.read_domain(app)
        domain.expected(state["pref"], receipt["last"], final=True)
        saved = dict(
            sha256=partial[n % 2]["digest"],
            path=str(folder / NAMES[n % 2] / "snapshot"),
            state=identity(last),
        )
        verify_resume(root, saved)
        require(
            saved["state"] == partial[n % 2]["state"] and state["tree"]["save"] == saved["sha256"],
            "diagnostic save changed",
        )
        if n < 2:
            (e,) = j[n * 3 + 1]["data"]["exits"]
            watch.check_clock(receipt, e["stamp"])
            require(
                e["receipt"] == receipt
                and e["result"]
                == watch.replay(shutdown.sample_path(st, receipt), operations.SAMPLE, receipt)
                and start["resume"] is None
                and e["result"]["state"]["tree"]["save"] == saved["sha256"]
                and partial[n]["launch"] == receipt["launch"]
                and partial[n]["capture"] == last["sha256"]
                and partial[n]["sibling"] == partial[n]["sibling_after"]
                and partial[n]["receipts_sha256"] == file_hash(run / "investigator/receipts.jsonl")
                and partial[n]["save_path"] == str(root)
                and partial[n]["prefs"] == str(path),
                "incorrect original seal",
            )
        else:
            require(
                start["resume"] == saved
                and job["resume"] == domain.hashed(saved)
                and not safe(shutdown.sample_path(st, receipt)).exists()
                and data[1]["discovered"] == last["game"],
                "missing interrupted trial",
            )
        retained[name] = tree_hash(run)
        exited.append(receipt)
    require(len(set(r["game"] for r in exited)) == 2, "shared slots")
    return dict(
        failure=failure,
        launches=3,
        model=0,
        keys=8,
        batches=17,
        receipts=exited,
        trees=retained,
        ledger=file_hash(folder / "results.jsonl"),
        assignment=file_hash(folder / "assignment.json"),
        negative=True,
        post_stop_only=domain.hashed(domain.read_domain(apps[0])),
    ), starts


def reference(st):
    result, _ = inspect(st)
    f = result["failure"]
    return dict(
        interrupted=True,
        launches=3,
        requests=0,
        measurements=2,
        accepted=False,
        ctime_after_mtime=(f["after"] - f["mtime"]) / 1e9,
        delta_from_exit=(
            f["after"]
            - st.journal("stability").items[4]["data"]["exits"][0]["stamp"]["exit"]["wall"]
        )
        / 1e9,
        evidence=domain.hashed(result),
    )


def verify(st, intact):
    result, starts = inspect(st)
    folder, spec = engine.registered(st, KEY)
    apps = [read(folder / t / "build.json") for t in spec["tokens"]]
    records = engine.inspect(st, KEY, folder, spec, apps, starts, intact)
    return domain.hashed([result, records])


def retired(st):
    require(
        st.journal("cleanup").items[-1]["kind"] == "retired"
        and retire.audit(st, KEY, lambda intact: verify(st, intact)) == "verified before removal",
        "old diagnostic export still active",
    )
    return reference(st)


def retire_products(st):
    require(st.journal("cleanup").head == BOUND, "already retired or incomplete")
    evidence = reference(st)
    require(evidence["evidence"] == EVIDENCE, "different failure")
    folder, _ = engine.registered(st, KEY)
    launcher.guard_workers(st, folder)
    launcher.guard_workers(st, st.home / "quarantine")
    journal = st.journals["removal"] = store.Journal(st.home, "removal", st.owner, create=True)

    def meter():
        store.validate_time(st.first)
        require(not safe(st.home / "STOP").exists(), "owner stop")
        capacity = store.Capacity(st)
        totals, free = capacity.sample()
        used = sum(totals.values())
        space.admit(free, used, 128 * space.MIB)
        journal.write("verify", used=used, free=free, at=time.monotonic())

    def confirm(intact):
        meter()
        if not intact:
            launcher.guard_workers(st, st.home / "quarantine")
        return verify(st, intact)

    meter()
    atomic(st.home / "records" / "incident.json", evidence)
    retire.retire(st, KEY, confirm)
    meter()
    require(evidence == retired(st), "negative evidence changed")
    return evidence


EVIDENCE = "03d2a733b0e3a175cb2fecfa63c4e65e3683bfad95fe93e793e4efe8bd60e468"
