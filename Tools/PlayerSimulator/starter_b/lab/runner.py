"""One export at a time under the diagnostic registration. No model entry point."""

import time
from contextlib import nullcontext

from campaign2 import registration
from player_sim.storage import canonical, digest, read, require
from sixway import retire
from sixway.experiment import log
from sixway.space import MIB

from .. import domain, shutdown
from . import engine, measure, operations, plan, store
from .runtime import export_wait, launcher


class ScriptsOnly:
    """Implement just the script clock and empty call index required by engine.run_one."""

    attempts = ()
    receipts = ()
    fault = None

    def __init__(self, st, space):
        self.store, self.capacity, self.book = st, space, self

    def check(self, seconds=0):
        self.store.running()
        store.validate_time(self.store.first, seconds)

    def ready(self):
        self.check()


def closed(st):
    names = [v["unit"] for v in log(st, "closed")]
    require(
        names
        == [r["data"]["unit"] for r in st.journal("cleanup").items if r["kind"] == "retired"]
        == [r["data"]["unit"] for r in st.journal("events").items if r["kind"] == "end"]
        == [r["unit"] for r in log(st, "opened")]
        == list(operations.UNITS)[: len(names)],
        "ongoing or interrupted export",
    )
    return names


def order(st, names):
    expected = [(unit, name) for unit in names for name in operations.revised(unit)]
    sealed, trials = shutdown.order_check(st.journal("stability"), expected)
    prior = []
    for group, job, result in trials:
        if not prior or group is not prior[-1][0]:
            store.check_roster(
                group["unit"],
                [x["run"] for x in group["trials"]],
                group["delay"],
                prior,
                amended=True,
            )
        prior.append((group, job, result))
    domain.unique([record["app"] for record in sealed.values()])
    domain.protect(sealed)
    return trials


def policy(st, unit):
    if unit in operations.OBSERVE:
        return st.observation
    from . import validation

    return validation.policy(st)


def variant(st, unit):
    if unit in operations.OBSERVE:
        return nullcontext()
    from . import validation

    return validation.variant(st, unit)


def verify(st, unit, intact):
    st.validate(idle=True)
    (opened,) = [r for r in log(st, "opened") if r["unit"] == unit]
    (complete,) = [r for r in log(st, "closed") if r["unit"] == unit]
    (began,) = [
        r["data"]
        for r in st.journal("events").items
        if r["kind"] == "begin" and r["data"]["unit"] == unit
    ]
    require(
        opened["operations"] == operations.signature() and began["revision"] == opened["revision"],
        "unregistered operation",
    )
    folder, spec = engine.registered(st, unit)
    apps = [read(folder / t / "build.json") for t in spec["tokens"]]
    domain.unique(apps)
    results = complete["results"]
    if unit == "isolation":
        starts, proof = launcher.audit_isolation()
        require(
            proof == results and proof["ledger"] == str(folder / "results.jsonl"), "wrong isolation"
        )
    elif unit in ("samples", "gaps"):
        starts = measure.inspect(st, unit, folder, apps, results)
    elif unit == "cycles":
        from . import cycles

        starts = cycles.inspect(st, folder, apps, results)
    else:
        require(set(results) == set(operations.order(unit)), "missing witness")
        starts = [
            engine.verify_run(st, unit, folder, j, a, results[j.name], ScriptsOnly(st, None))
            for j, a in zip(operations.UNITS[unit], apps, strict=True)
        ]
    require([s["run"] for s in starts] == operations.revised(unit), "wrong trial order")
    inspection = engine.inspect(st, unit, folder, spec, apps, starts, intact)
    records = shutdown.audit_unit(engine, st, unit, policy(st, unit))
    _, trials = shutdown.recover(st.journal("stability"))
    subgroup = [(j, e) for g, j, e in trials if g["unit"] == unit]
    require(
        [x[0]["app"] for x in subgroup] == [s["build"] for s in starts], "launch manifest mismatch"
    )
    for j, entry in subgroup:
        run = folder / j["run"]
        if unit in ("samples", "gaps"):
            setup = read(run / "setup.json")
        elif unit in ("isolation", "cycles"):
            setup = None
        else:
            setup = read(run / "record.json")["setup"]
        if setup and setup.get("restored"):
            require(
                not setup["restored"]["differences"]
                and setup["restored"]["snapshot"] == entry["result"]["state"]["tree"]["save"],
                "restored save changed",
            )
    evidence = [opened, complete, inspection, records, began]
    if unit not in operations.OBSERVE:
        from . import validation

        evidence.append(validation.inspect(st, unit, folder))
    return digest(canonical(evidence))


def audit(st):
    names = closed(st)
    order(st, names)
    for unit in names:
        with variant(st, unit):
            result = retire.audit(st, unit, lambda intact: verify(st, unit, intact))
            require(result == "verified before removal", "missing retirement")
    return names


def finish(st, space, unit):
    st.validate(idle=True)
    folder, _ = engine.registered(st, unit)
    order(st, [v["unit"] for v in log(st, "closed")])
    space.known.clear()
    space.check("before-retirement", 128 * MIB)
    launcher.guard_workers(st, folder)
    launcher.guard_workers(st, st.home / "quarantine")

    def confirm(intact):
        space.check("replay", 32 * MIB)
        if not intact:
            launcher.guard_workers(st, st.home / "quarantine")
        return verify(st, unit, intact)

    retire.retire(st, unit, confirm)
    return space.boundary("retired-" + unit)


def collect(st, space, unit):
    runner = ScriptsOnly(st, space)
    selected = policy(st, unit)
    guard = shutdown.Guard(engine, st, space, unit, selected)
    engine.instrument.install(st.home)
    if unit not in ("isolation", "cycles"):
        engine.mac.require_isolated(launcher.CFG)
    print("Beginning", unit, flush=True)
    with export_wait.compiler_barrier(space):
        if unit == "isolation":
            with guard.install():
                return launcher.isolate(st, space)
        n = operations.count(unit)
        space.phase(unit, builds=n, evidence=384 * MIB)
        folder, apps = launcher.create(st, space, unit, n)
    if unit in ("samples", "gaps"):
        return measure.execute(st, space, unit, folder, apps, selected)
    with guard.install():
        if unit == "cycles":
            from . import cycles

            return cycles.execute(st, space, folder, apps)
        return {
            job.name: engine.run_one(runner, unit, folder, apps, job, app)
            for job, app in zip(operations.UNITS[unit], apps, strict=True)
        }


def execute(st, units):
    revision = registration.current()
    previous = closed(st)
    require(
        units and previous + list(units) == list(operations.UNITS)[: len(previous) + len(units)],
        "invalid diagnostic stage",
    )
    require(
        st.enrollment["revision"] == revision or not set(units).intersection(operations.OBSERVE),
        "changed observation implementation",
    )
    order(st, previous)
    st.start()
    events = st.journal("events")
    space = store.Capacity(st)
    for unit in units:
        st.running()
        store.validate_time(st.first, plan.LIMITS["build_seconds"])
        require(registration.current() == revision, "changed implementation")
        try:
            with variant(st, unit):
                events.write(
                    "begin",
                    unit=unit,
                    revision=revision,
                    driver=digest(engine.instrument.source()),
                    elapsed=store.validate_time(st.first),
                )
                st.journal("assignments").write(
                    "opened", unit=unit, operations=operations.signature(), revision=revision
                )
                results = collect(st, space, unit)
                st.journal("assignments").write("closed", unit=unit, results=results)
                finish(st, space, unit)
                events.write("end", unit=unit, elapsed=store.validate_time(st.first))
                print(
                    "Validated",
                    unit,
                    "elapsed",
                    round(store.validate_time(st.first), 1),
                    "seconds",
                    flush=True,
                )
        except BaseException as exc:
            from campaign2.owner import fault

            events.write("halt", unit=unit, **fault(exc))
            raise
    return status(st)


def status(st):
    events = st.journal("events").items
    logbook = st.journal("stability")
    spent = sum(len(e["data"]["trials"]) for e in logbook.items if e["kind"] == "reserve")
    finished = sum(len(e["data"]["exits"]) for e in logbook.items if e["kind"] == "sealed")
    readings = st.journal("capacity").items
    return dict(
        study=plan.STUDY,
        requests=0,
        launched_or_reserved=spent + getattr(st, "prior_attempts", 0),
        prior_rejected=getattr(st, "prior_attempts", 0),
        sealed=finished,
        checks=sum(e["kind"] == "checked" for e in logbook.items),
        approved=plan.LIMITS["launches"],
        signature=operations.signature(),
        last=events[-1] if events else None,
        spent_seconds=events[-1]["data"]["elapsed"]
        if events and events[-1]["kind"] == "closed"
        else max(time.time() - st.first["wall"], time.monotonic() - st.first["ticks"])
        if st.first
        else 0,
        peak=max(
            getattr(st, "prior_peak", 0), max((e["data"]["used"] for e in readings), default=0)
        ),
        measured=readings[-1]["data"]["used"] if readings else 0,
        retired=[e["data"]["unit"] for e in st.journal("cleanup").items if e["kind"] == "retired"],
    )
