"""From the completed observation series to a prospective, independently verified release."""

from collections import Counter
from contextlib import contextmanager
from itertools import combinations
from math import ceil
from types import SimpleNamespace

from campaign2 import registration
from player_sim.storage import BASE, atomic, digest, file_hash, new_dir, read, require, safe
from sixway import space

from .. import domain, settling, shutdown
from .. import instrument as corrected
from . import engine, incident, operations, runner, scripts, store
from .runtime import engine as bridge

ORDERS = ("cycles", "witness")
PLAN = "validation.json"
VERSION = "matched"
MARK = "measured-shutdown-1"


def code():
    # Only shutdown and observation sources. Later B-specific commands cannot
    # change the prior evidence gate or the already validated game driver.
    files = [
        BASE / "starter_b" / p
        for p in (
            "__init__.py",
            "domain.py",
            "instrument.py",
            "MatchTiles.cs",
            "settling.py",
            "shutdown.py",
            "watch.py",
        )
    ]
    files.extend(sorted((BASE / "starter_b/lab").glob("*.py")))
    return domain.hashed({str(p.relative_to(BASE)): file_hash(p) for p in files})


def stats(trials):
    events = [d for _, _, e in trials for d in e["result"]["changes"]]
    return dict(
        count=len(trials),
        samples=sum(e["result"]["samples"] for _, _, e in trials),
        changes=dict(Counter(d["kind"] for d in events)),
        changed_keys=dict(Counter(k for d in events for k in d["keys"])),
        max_content=max((e["by"] for e in events if e["kind"] != "metadata"), default=0),
        max_any=max((e["by"] for e in events), default=0),
        max_gap=max((e["result"]["max_gap"] for _, _, e in trials), default=0),
    )


def select(observed):
    require(observed["count"] == 17 and observed["max_gap"] <= 1.5, "insufficient baseline")
    minimum = max(24, ceil(observed["max_any"] + 4))
    quiet = 6
    require(minimum <= 38, "uncontained latency")
    return dict(
        protocol=settling.REVISION, minimum=minimum, quiet=quiet, timeout=50, step=0.20, max_gap=1.5
    )


def basis(st):
    _, trials = shutdown.recover(st.journal("stability"))
    observed = [t for t in trials if t[0]["unit"] in operations.OBSERVE]
    summary = stats(observed)
    authority = file_hash(BASE / "Docs/Campaign-2-Starter-B-Revision.md")
    require(
        authority == "aebae3041c6c8ebfb09fc73efac62e15ed2a12facdb0eee291eba274a8412d97",
        "changed revision",
    )
    return dict(
        version=MARK,
        authority=authority,
        study=st.owner,
        first=st.first,
        original=incident.EVIDENCE,
        observation=domain.hashed(observed),
        summary=summary,
        policy=select(summary),
        driver=digest(corrected.source()),
        units=list(ORDERS),
        series={k: operations.revised(k) for k in ORDERS},
        integrated=["test-a", "test-b", "clock-a", "controls", "field-a", "harvest"],
        code=code(),
        requirements=dict(
            cycles=3,
            cold=4,
            paired=3,
            unknown_writes=0,
            measurement_attempts=20,
            corrected_attempts=12,
            cumulative=32,
            requests=0,
        ),
    )


def policy(st):
    spec = read(st.home / PLAN)
    require(
        spec["version"] == MARK and spec["policy"] == select(spec["summary"]), "unverified policy"
    )
    return spec["policy"]


@contextmanager
def variant(st, unit):
    require(unit in ORDERS, "unknown camera deployment")
    dest = st.home / VERSION

    def install(home):
        require(home == st.home, "foreign installation")
        return corrected.install(dest)

    driver = SimpleNamespace(
        install=install,
        source=corrected.source,
        overlay=corrected.overlay,
        DIALOGUE=corrected.DIALOGUE,
        restored_scripts=corrected.restored_scripts,
    )
    old = (engine.instrument, bridge.instrument, engine.build.HELPERS)
    require(
        engine.build is bridge.build and engine.instrument is bridge.instrument,
        "conflicting driver",
    )
    engine.instrument = bridge.instrument = driver
    engine.build.HELPERS = install(st.home)
    try:
        yield
    finally:
        engine.instrument, bridge.instrument, engine.build.HELPERS = old


def inspect(st, unit, folder):
    return {j.name: corrected.audit_camera(folder / j.name) for j in operations.UNITS[unit]}


def qualification(st):
    require(runner.closed(st) == list(operations.OBSERVE + ORDERS), "missing trials")
    entries = [
        e
        for e in st.journal("events").items
        if e["kind"] == "begin" and e["data"]["unit"] in ORDERS
    ]
    spec = read(st.home / PLAN)
    require(
        {**basis(st), "revision": spec["revision"]} == spec
        and len(entries) == 2
        and all(
            e["data"]["revision"] == spec["revision"] and e["data"]["driver"] == spec["driver"]
            for e in entries
        ),
        "unregistered validation",
    )
    trials = runner.order(st, operations.OBSERVE + ORDERS)
    recent = [e for e in trials if e[0]["unit"] in ORDERS]
    require(
        len(trials) + st.prior_attempts == 32
        and len(recent) == 12
        and sum(j["resume"] is not None for _, j, _ in recent) == 4,
        "bad accounting",
    )
    # One common checkpoint per world. Exact signatures include the raw
    # exposure, normalized view and both scripted consequences.
    matches = {}
    cameras = {}
    for unit in ORDERS[1:]:
        folder, _ = engine.registered(st, unit)
        cameras[unit] = inspect(st, unit, folder)
    for case in ("w1", "w2"):
        unit = "witness"
        copies = [
            engine.record(st, unit, j.name)[1]["setup"]
            for j in operations.UNITS[unit]
            if j.scenario == case
        ]
        comparisons = [scripts.witnesses(a, b) for a, b in combinations(copies, 2)]
        matches[case] = dict(
            copies=len(copies),
            eligible=sum(v["available"] for v in copies),
            comparisons=comparisons,
            matched=bool(comparisons) and all(c["matched"] for c in comparisons),
        )
    require(
        len({engine.parent(st, w)["state"]["seed"] for w in ("w1", "w2")}) == 2, "world collision"
    )
    return dict(
        scope="zero inference",
        status="verified",
        plan=domain.hashed(spec),
        stability=st.journal("stability").head,
        assignment=st.journal("assignments").head,
        retirement=st.journal("cleanup").head,
        attempts=len(trials) + st.prior_attempts,
        correction=spec["policy"],
        observations=spec["summary"],
        corrected=stats(recent),
        alternating_cycles=3,
        cold_resumes=4,
        arrangements=3,
        protected_failures=0,
        matched=matches,
        integrated=spec["integrated"],
        cameras=cameras,
    )


def run(st):
    require(
        runner.closed(st) == list(operations.OBSERVE) and not safe(st.home / PLAN).exists(),
        "duplicate or premature validation",
    )
    runner.audit(st)
    st.running()
    spec = dict(**basis(st), revision=registration.current())
    store.Capacity(st).check("validation-registration", 32 * space.MIB)
    corrected.install(new_dir(st.home / VERSION), creating=True)
    atomic(st.home / PLAN, spec)
    runner.execute(st, ORDERS)
    runner.audit(st)
    result = qualification(st)
    st.running()
    atomic(st.home / "records/qualification.json", result)
    store.Capacity(st).check("final", 8 * space.MIB)
    st.journal("events").write(
        "closed", qualification=domain.hashed(result), elapsed=store.validate_time(st.first)
    )
    return result


def verified(st, *, full):
    closing = st.journal("events").items[-1]
    require(
        closing["kind"] == "closed"
        and 0 < closing["data"]["elapsed"] < 14400
        and not safe(st.home / "STOP").exists(),
        "incomplete shutdown qualification",
    )
    if full:
        runner.audit(st)
    result = qualification(st)
    require(
        result == read(st.home / "records/qualification.json")
        and domain.hashed(result) == closing["data"]["qualification"],
        "changed release evidence",
    )
    return result
