"""Measure owned post-exit files without altering the historical bridge or its receipts."""

import time
from contextlib import contextmanager
from datetime import datetime

from player_sim.storage import append, checked_id, file_hash, require, rows, safe

from . import domain


def evidence(run, app):
    start, end = rows(run / "launches.jsonl")
    r = rows(run / "investigator/receipts.jsonl")[-1]["receipt"]
    info = start["info"]
    require(
        start["event"] == "start"
        and start["build"] == app
        and info["bundle"] == app["bundle"]
        and info["root"] == str(domain.owner(app)[0])
        and start["run"] == run.name
        and r["launch"] == info["launch"]
        and end["event"] == "exit"
        and end["code"] == 0
        and end["pid"] == start["pid"] > 0
        and not r["pending"],
        "unverified exit",
    )
    receipt = dict(
        launch=checked_id(info["launch"]),
        pid=end["pid"],
        code=end["code"],
        started=start["utc"],
        exited=end["utc"],
        last=r["lastGame"] or "",
        game=r["game"] or "",
        restored=domain.hashed(start["resume"]) if start["resume"] else None,
    )
    settings = safe(run / "investigator" / receipt["launch"] / "local-settings.json")
    if settings.exists():
        from .settling import controls

        receipt["settings"] = controls(settings, receipt["launch"], r["batch"])
    return receipt


@contextmanager
def timestamps(mac, run):
    """Time the existing append immediately after Popen and after child.wait()."""
    stamps = {}
    previous = mac.append

    def stamp(path, **fields):
        event = fields.get("event")
        if path == run / "launches.jsonl" and event in ("start", "exit"):
            require(event not in stamps, "duplicate lifecycle event")
            stamps[event] = dict(mono=time.monotonic(), wall=time.time_ns())
        return previous(path, **fields)

    mac.append = stamp
    try:
        yield stamps
        require(list(stamps) == ["start", "exit"], "missing lifecycle event")
    finally:
        mac.append = previous


def check_clock(receipt, stamps):
    require(stamps["exit"]["mono"] > stamps["start"]["mono"], "nonpositive game interval")
    # Start.utc comes from launch.json, written before Popen. Exit.utc is
    # appended directly after the monotonic stamp. Neither measures kernel delay.
    delta = datetime.fromisoformat(receipt["exited"]).timestamp() - stamps["exit"]["wall"] / 1e9
    require(-0.001 <= delta < 1.5, "shutdown clock skew")


class Window:
    """Per-domain observation with a minimum horizon AND consecutive quiet period."""

    def __init__(self, policy, last, validator=domain.expected):
        self.p, self.last, self.validate = policy, last, validator
        self.at = self.changed = self.state = None
        self.transitions = []
        self.count = 0
        self.largest = 0
        self.ready = False

    def feed(self, at, state):
        require(0 <= at <= self.p["timeout"], "post-exit timeout")
        require(self.at is None or at > self.at, "post-exit clock")
        gap = at - (self.at or 0)
        self.largest = max(self.largest, gap)
        require(self.largest <= self.p["max_gap"], "unobserved post-exit interval")
        self.validate(state["pref"], self.last)
        if not self.state:
            self.changed = at
        else:
            require(self.state["tree"] == state["tree"], "save or support changed after exit")
            diff = domain.changes(self.state["pref"], state["pref"])
            if diff:
                require(diff["kind"] != "removed", "preference disappeared after exit")
                self.transitions.append(dict(after=self.at, by=at, **diff))
                self.changed = at
        self.count += 1
        self.at, self.state = at, state
        self.ready = (
            bool(state["pref"]) and at >= self.p["minimum"] and at - self.changed >= self.p["quiet"]
        )
        return self.ready

    def finish(self):
        require(self.ready, "insufficient observation")
        self.validate(self.state["pref"], self.last, final=True)
        return dict(
            samples=self.count,
            seconds=self.at,
            max_gap=self.largest,
            changes=self.transitions,
            state=self.state,
        )


def observe(path, app, start, window, check, *, clock=time.monotonic, pause=time.sleep):
    """Every observation is durable. Unchanged samples reference a full earlier record."""
    require(not safe(path).exists(), "overlapping observation")
    next_check = 0
    while True:
        then = clock()
        state = domain.read_domain(app)
        now = clock()
        offset = now - start
        require(then >= start and then <= now, "invalid process offset")
        entry = dict(at=offset, reading=then - start, hash=domain.hashed(state))
        if window.state != state:
            entry["state"] = state
        append(path, **entry)
        ready = window.feed(offset, state)
        if ready or offset >= next_check:
            check()
            next_check = offset + 1
        if ready:
            result = window.finish()
            require(clock() - start <= window.p["timeout"], "settled too late")
            return dict(**result, source=file_hash(path))
        pause(max(0, then + window.p["step"] - clock()))


def replay(path, policy, receipt, validator=domain.expected):
    """Check continuous coverage from raw relative times and all transition bounds."""
    raw = rows(path)
    state = None
    times = []
    for row in raw:
        if "state" in row:
            require(row["state"] != state, "duplicate transition")
            state = row["state"]
        require(
            state
            and row["hash"] == domain.hashed(state)
            and 0 <= row["reading"] <= row["at"]
            and (not times or times[-1][0] < row["reading"]),
            "sample mismatch",
        )
        times.append((row["at"], state))
    require(times, "empty series")
    # Independent reconstruction. Never consult an aggregate to find the last write.
    previous = None
    changes = []
    last_change = times[0][0]
    peak = 0
    since = 0
    for i, (at, state) in enumerate(times):
        pref = state["pref"]
        validator(pref, receipt["last"], final=i + 1 == len(times))
        require(
            state["tree"] == times[0][1]["tree"]
            and at <= policy["timeout"]
            and (pref or not previous),
            "unexpected domain or time",
        )
        if i and previous != pref:
            changes.append(dict(after=since, by=at, **domain.changes(previous, pref)))
            last_change = at
        peak = max(peak, at - since)
        previous, since = pref, at
        if pref and at >= policy["minimum"] and at - last_change >= policy["quiet"]:
            require(i + 1 == len(times), "unregistered extra sample")
    require(
        previous
        and peak <= policy["max_gap"]
        and since >= policy["minimum"]
        and since - last_change >= policy["quiet"],
        "insufficient shutdown evidence",
    )
    return dict(
        samples=len(raw),
        seconds=since,
        max_gap=peak,
        changes=changes,
        state=state,
        source=file_hash(path),
    )
