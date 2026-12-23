"""Only a committed seal AND a post-seal comparison release a launch.

A diagnostic pair is one prospective measurement of two never-sealed products.
Only the zero-inference observation controller may reserve a pair. The ordinary
launcher always reserves a single product, including every cold resume.
"""

import time
from contextlib import contextmanager
from pathlib import Path

from player_sim.storage import checked_id, read, require, safe
from sixway.space import MIB

from . import domain, settling, watch


def fingerprint(sealed):
    return domain.hashed({k: v["state"] for k, v in sealed.items()})


def recover(log):
    """Rebuild the protected set from complete transactions. Never repair a mismatch."""
    sealed = {}
    trials = []
    released = 0
    if hasattr(log, "path"):
        from player_sim.storage import rows

        log._check()
        require(rows(log.path) == log.items, "changed launch transaction")
    require(len(log.items) % 3 == 0, "interrupted shutdown transaction")
    for i in range(0, len(log.items), 3):
        group = log.items[i : i + 3]
        require([e["kind"] for e in group] == ["reserve", "sealed", "checked"], "unsettled launch")
        begin, results, end = (e["data"] for e in group)
        require(
            begin["protected"] == fingerprint(sealed) and len(begin["trials"]) in (1, 2),
            "lost sibling",
        )
        keys = [v["app"]["bundle"] for v in begin["trials"]]
        require(
            len(keys) == len(set(keys)) and (len(keys) == 1) == (begin["delay"] is None),
            "unexpected launch group",
        )
        others = {k: v for k, v in sealed.items() if k not in keys}
        require(results["protected"] == fingerprint(others), "inconsistent stabilization")
        for job, entry in zip(begin["trials"], results["exits"], strict=True):
            app = job["app"]
            bundle = app["bundle"]
            prior = sealed.get(bundle)
            require(
                (not prior and job["resume"] is None)
                or (
                    prior
                    and prior["app"] == app
                    and job["resume"]
                    and len(keys) == 1
                    and begin["unit"] in ("isolation", "cycles")
                ),
                "shared or foreign product",
            )
            require(entry["receipt"]["restored"] == job["resume"], "wrong restart")
            sealed[bundle] = dict(app=app, state=entry["result"]["state"])
            trials.append((begin, job, entry))
        evidence = dict(protected=fingerprint(sealed))
        if begin.get("policy", {}).get("protocol") == settling.REVISION:
            require(
                begin["mono"] >= released
                and len(keys) == 1
                and end.get("released", 0)
                >= entry["stamp"]["exit"]["mono"] + entry["result"]["seconds"],
                "overlapping or premature authorization",
            )
            released = end["released"]
            evidence["released"] = released
        require(end == evidence, "invalid sibling recheck")
    return sealed, trials


def assignment(engine, st, unit, name, app):
    folder, spec = engine.registered(st, unit)
    token = app["bundle"].split(".")[-1]
    require(
        token in spec["tokens"]
        and read(folder / checked_id(token) / "build.json") == app
        and Path(app["app"]).parent == folder / token,
        "product not owned by assignment",
    )
    return safe(folder / checked_id(name))


def sample_path(st, receipt):
    return st.home / "records" / ("shutdown-" + checked_id(receipt["launch"]) + ".jsonl")


class Guard:
    def __init__(self, engine, st, space, unit, policy):
        self.engine, self.st, self.space, self.unit = engine, st, space, unit
        self.policy = policy
        self.log = st.journal("stability")
        self.sealed, self.trials = recover(self.log)
        self.pending = None
        self.launch = engine.launcher.game
        self.last_full = 0

    def reserve(self, jobs, delay=None):
        self.st.validate(idle=True)
        self.st.running()
        self.log._check()
        require(not self.pending and len(self.log.items) % 3 == 0, "blocked by unresolved shutdown")
        self.st.admit_launch(self.unit, [run.name for _, run, _ in jobs], delay, self.trials)
        self.space.check("before-authorization", 8 * MIB)
        trials = []
        remaining = self.sealed.copy()
        for app, run, resume in jobs:
            require(
                assignment(self.engine, self.st, self.unit, run.name, app) == run, "misdirected run"
            )
            require(not (run / "launches.jsonl").exists(), "launch already spent")
            prior = remaining.pop(app["bundle"], None)
            if resume:
                require(
                    self.unit in ("isolation", "cycles")
                    and prior
                    and prior["app"] == app
                    and prior["state"]["tree"]["save"] == resume["sha256"]
                    and len(jobs) == 1,
                    "unverified cold application",
                )
            else:
                require(not prior, "product already used")
                self.engine.build.fresh(app["bundle"], app["product"])
            trials.append(
                dict(app=app, run=run.name, resume=domain.hashed(resume) if resume else None)
            )
        domain.unique([*(e["app"] for e in remaining.values()), *(a for a, _, _ in jobs)])
        data = dict(
            unit=self.unit,
            trials=trials,
            protected=domain.protect(self.sealed),
            policy=self.policy,
            delay=delay,
            mono=time.monotonic(),
        )
        self.log.write("reserve", **data)
        self.pending = data
        self.others = remaining

    def recheck(self):
        self.st.running()
        require(domain.protect(self.others) == fingerprint(self.others), "changed protected set")

    @contextmanager
    def last_check(self, app, resume):
        """Close the executable hashing interval before Popen, without bypassing preflight."""
        if self.policy.get("protocol") != settling.REVISION:
            yield
            return
        original = self.engine.mac.preflight
        seen = False

        def inspect(cfg, descriptor, restored=None):
            nonlocal seen
            require(descriptor == app and restored == resume and not seen, "unregistered preflight")
            opened = original(cfg, descriptor, restored)
            self.recheck()
            if restored:
                require(
                    self.sealed[app["bundle"]]["state"] == domain.read_domain(app),
                    "cold domain changed during preflight",
                )
            else:
                require(not domain.owner(app)[1].exists(), "foreign preference before startup")
            seen = True
            return opened

        self.engine.mac.preflight = inspect
        try:
            yield
            require(seen, "unverified preflight")
        finally:
            self.engine.mac.preflight = original

    @contextmanager
    def playing(self, app, run, resume, until, index):
        self.st.validate(idle=True)
        self.recheck()
        require(
            self.pending
            and self.pending["trials"][index]
            == dict(app=app, run=run.name, resume=domain.hashed(resume) if resume else None),
            "unregistered player",
        )
        with self.last_check(app, resume), watch.timestamps(self.engine.mac, run) as stamp:
            with self.launch(self.space, app, run, resume, until=until) as channels:
                yield channels
        self.st.validate(idle=True)
        receipt = watch.evidence(run, app)
        watch.check_clock(receipt, stamp)
        self.last = dict(receipt=receipt, stamp=stamp)

    def start(self, app):
        record = self.last.copy()
        exit_time = record["stamp"]["exit"]["mono"]
        path = sample_path(self.st, record["receipt"])
        verify = settling.validator(self.policy, record["receipt"], self.sealed.get(app["bundle"]))
        window = watch.Window(self.policy, record["receipt"]["last"], verify)

        def complete(check):
            measured = watch.observe(path, app, exit_time, window, check)
            return dict(**record, result=measured)

        return complete

    def checkpoint(self):
        self.st.running()
        if time.monotonic() - self.last_full > 3:
            self.recheck()
            self.space.check("shutdown", 8 * MIB)
            self.last_full = time.monotonic()

    def finish(self, exits):
        self.st.validate(idle=True)
        self.recheck()
        self.space.check("seal", 8 * MIB)
        new = self.others.copy()
        for job, entry in zip(self.pending["trials"], exits, strict=True):
            app = job["app"]
            receipt = entry["receipt"]
            result = entry["result"]
            require(
                result
                == watch.replay(
                    sample_path(self.st, receipt),
                    self.policy,
                    receipt,
                    settling.validator(self.policy, receipt, self.sealed.get(app["bundle"])),
                )
                and result["state"] == domain.read_domain(app),
                "unaccounted change before seal",
            )
            if receipt["last"]:
                self.engine.mac.verify_preference(domain.owner(app)[1], receipt["last"])
            new[app["bundle"]] = dict(app=app, state=result["state"])
        if len(exits) == 2:
            require(
                exits[1]["stamp"]["start"]["mono"] - exits[0]["stamp"]["exit"]["mono"]
                >= self.pending["delay"],
                "overlap or early second start",
            )
        self.log.write("sealed", exits=exits, protected=fingerprint(self.others))
        self.st.running()
        digest = domain.protect(new)
        require(digest == fingerprint(new), "sealed state changed")
        fields = {}
        if self.policy.get("protocol") == settling.REVISION:
            settling.distinct(new)
            fields["released"] = time.monotonic()
        self.log.write("checked", protected=digest, **fields)
        self.sealed, self.trials = recover(self.log)
        self.pending = None
        for entry in exits:
            result = entry["result"]
            print(
                "Verified exit",
                result["samples"],
                "samples",
                round(result["seconds"], 2),
                "seconds",
                [(round(c["by"], 3), c["kind"], c["keys"]) for c in result["changes"]],
                flush=True,
            )

    @contextmanager
    def single(self, space, app, run, resume=None, *, until):
        require(self.space is space, "unowned monitor")
        self.reserve([(app, run, resume)])
        with self.playing(app, run, resume, until, 0) as pair:
            yield pair
        self.recheck()
        result = self.start(app)(self.checkpoint)
        self.finish([result])

    @contextmanager
    def install(self):
        launcher = self.engine.launcher
        require(launcher.game is self.launch and self.pending is None, "conflicting observer")
        launcher.game = self.single
        try:
            yield
            require(self.pending is None, "shutdown incomplete")
        finally:
            launcher.game = self.launch


def audit_unit(engine, st, unit, policy):
    log = st.journal("stability")
    sealed, trials = recover(log)
    rows = [(group, job, exit) for group, job, exit in trials if group["unit"] == unit]
    hashes = []
    previous = {}
    for group, job, exit in rows:
        run = assignment(engine, st, unit, job["run"], job["app"])
        receipt = watch.evidence(run, job["app"])
        watch.check_clock(receipt, exit["stamp"])
        require(
            group["policy"] == policy
            and receipt == exit["receipt"]
            and group["mono"] <= exit["stamp"]["start"]["mono"]
            and exit["result"]
            == watch.replay(
                sample_path(st, receipt),
                policy,
                receipt,
                settling.validator(policy, receipt, previous.get(job["app"]["bundle"])),
            ),
            "shutdown reconstruction failed",
        )
        previous[job["app"]["bundle"]] = dict(app=job["app"], state=exit["result"]["state"])
        if policy.get("protocol") == settling.REVISION:
            settling.distinct(previous)
        hashes.append(domain.hashed([group, job, exit]))
    domain.protect(sealed)
    if policy.get("protocol") == settling.REVISION:
        settling.distinct(sealed)
    return domain.hashed(hashes)


def order_check(log, expected):
    sealed, trials = recover(log)
    actual = []
    last = 0
    launches = set()
    for i, (group, job, entry) in enumerate(trials):
        actual.append((group["unit"], job["run"]))
        stamp = entry["stamp"]
        prior = last
        last = stamp["exit"]["mono"]
        launch = entry["receipt"]["launch"]
        require(
            launch not in launches and last > stamp["start"]["mono"] >= prior,
            "duplicate or overlapping player",
        )
        launches.add(launch)
        if group["delay"] is not None and group["trials"][1] == job:
            require(
                i > 0
                and trials[i - 1][0] == group
                and stamp["start"]["mono"] >= prior + group["delay"],
                "early paired start",
            )
        else:
            require(group["mono"] >= prior, "reservation before prior exit")
    require(actual == expected, "unplanned player")
    return sealed, trials
