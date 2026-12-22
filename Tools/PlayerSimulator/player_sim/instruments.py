"""Operator-only measurement sessions, never installed in the autonomous runner."""

import select
import sys
import time
from contextlib import contextmanager

from . import build, checkpoints, design, mac, pilot, resources, session
from .controls import tap, validate
from .storage import (
    BASE,
    ROOT,
    Refused,
    append,
    atomic,
    canonical,
    checked_id,
    digest,
    exclusive,
    file_hash,
    new_dir,
    now,
    read,
    require,
    rows,
    uid,
)

TIMING = BASE / "plans/timing-v1.json"
VIEW = [1280, 800]


class Instruments:
    def __init__(self, cfg, folder, app, window):
        self.cfg, self.folder, self.app, self.window = cfg, folder, app, window
        self.total = 0

    def check(self, count, expected_seconds=0):
        require(self.total + count <= self.window.limits.decisions, "script budget exhausted")
        require(self.window.remaining() > expected_seconds + 35, "script time limit")
        self.window.check(session.usage(self.folder), session.RESERVE)

    @contextmanager
    def launch(self, label, snapshot=None):
        self.check(2, 100)
        self.total += 2  # reserve initial capture and shutdown before launch
        run = mac.new_run(self.folder, checked_id(label))
        print("Session", run, flush=True)
        with mac.game(self.cfg, self.app, run, VIEW, snapshot) as (bridge, view):
            yield Exposure(self, run, bridge, view)
        append(
            self.folder / "sessions.jsonl",
            run=run.name,
            batches=bridge.number,
            launches=file_hash(run / "launches.jsonl"),
            journal=file_hash(run / "decisions.jsonl"),
            receipts=file_hash(run / "investigator/receipts.jsonl"),
            exposures=file_hash(run / "exposures.jsonl"),
        )


class Exposure:
    def __init__(self, rig, run, bridge, view):
        self.rig, self.run, self.bridge = rig, run, bridge
        self.history = []
        self.show(view)

    def show(self, view):
        self.view = view
        self.presented = time.monotonic()
        self.utc = now()
        print(
            self.rig.total,
            self.run.name,
            self.bridge.number,
            self.run / "views" / (digest(view) + ".png"),
            flush=True,
        )

    def receipt(self):
        return read(self.bridge.directory / f"done.{self.bridge.number}")

    def send(self, action, *, diagnostic=None, role="script", declaration=None):
        replied = time.monotonic()
        if action is not None:
            validate(action)
        self.rig.check(1, (diagnostic or {}).get("age", 0))
        self.rig.total += 1
        batch = self.bridge.number + 1
        append(
            self.run / "exposures.jsonl",
            batch=batch,
            role=role,
            action=action,
            presented=self.utc,
            host_presentation=self.presented,
            host_reply=replied,
            view=digest(self.view),
            diagnostic=diagnostic,
            declaration=declaration,
        )
        result = self.bridge.send(action, diagnostic=diagnostic)
        if action is not None:
            self.history.append((self.view, action))
        self.show(result)


@contextmanager
def equipment(cfg, group, protocol):
    require(group in ("r01", "r02"), "invalid operator assignment")
    with exclusive():
        spec = pilot.approval(cfg)
        cap = design.allocation(spec["plan"], group)
        destination = design.STUDY / group
        require(not destination.exists() and cap.builds == 1, "operator assignment taken")
        with resources.allocate(cfg, group, cap) as window:
            root = new_dir(destination)
            out = new_dir(ROOT / ("build-" + uid()))
            atomic(
                root / "assignment.json",
                dict(
                    id=group,
                    plan=spec["sha256"],
                    revision=pilot.clean(),
                    protocol=protocol,
                    build=str(out),
                    viewport=VIEW,
                    utc=now(),
                ),
            )
            print("Owned build", out, flush=True)
            (app,) = build.create(cfg, out, 1, deadline=window.until)
            atomic(root / "build.json", app)
            rig = Instruments(cfg, root, app, window)
            yield rig
            actual = sum(r["batches"] for r in rows(root / "sessions.jsonl"))
            require(rig.total == actual, "unaccounted batches")
            window.check(session.usage(root), 4096)
            atomic(
                root / "closed.json",
                dict(
                    batches=actual,
                    calls=window.calls,
                    sessions=file_hash(root / "sessions.jsonl"),
                    assignment=file_hash(root / "assignment.json"),
                    build=digest(canonical(app)),
                ),
            )


def command(window):
    require(window.remaining() > 36, "operator deadline")
    print("operator>", flush=True)
    require(select.select([sys.stdin], [], [], window.remaining() - 35)[0], "operator deadline")
    raw = sys.stdin.readline()
    require(raw, "missing operator request")
    return raw.strip().split()


def fixed_phase(phase=0):
    require(type(phase) is int and phase >= 0, "invalid phase")
    return dict(variants=True, target=phase > 0, phase=phase, fixedAmbient=0.0)


def scheduled(words, receipt):
    require(words and len(words) <= 16, "enter 1 to 16 controls")
    schedule = None
    if words[0] in ("burst", "match"):
        require(len(words) == 2, "a burst requires one control")
        phase = 0
        if words[0] == "match":
            variants = receipt.get("variants")
            require(variants and len(variants) == 4, "no preceding phase")
            phase = max(0, variants[0]["phase"])
        schedule = fixed_phase(phase)
        words = words[1:]
    if words[0] == "pair":
        require(len(words) == 2 and words[1] != "capture", "one choice for a pair")
        action = dict(kind="pause", keys=[]) if words[1] == "pause" else tap(*words[1].split("+"))
        # The second shot targets the phase chosen at the first exposure.
        return [(None, fixed_phase()), (action, "previous")]
    return [
        (
            None
            if word == "capture"
            else dict(kind="pause", keys=[])
            if word == "pause"
            else tap(*word.split("+")),
            schedule,
        )
        for word in words
    ]


def collect(exposure):
    """Private operator console. No inference, no route or automated cue selection."""
    while True:
        words = command(exposure.rig.window)
        if words == ["finish"]:
            return
        try:
            queue = scheduled(words, exposure.receipt())
            exposure.rig.check(len(queue))
        except Refused as error:
            print(str(error), flush=True)
            continue
        # A refusal after the first dispatch terminates the sequence. No retries.
        for action, diagnostic in queue:
            if diagnostic == "previous":
                phase = exposure.receipt()["variants"][0]["phase"]
                diagnostic = fixed_phase(max(0, phase))
            exposure.send(action, diagnostic=diagnostic, role="operator")


def timing(cfg):
    protocol = read(TIMING)
    require(
        protocol["assignment"] == "r01" and protocol["ages"] == [1, 9, 11, 18],
        "different timing protocol",
    )
    with equipment(cfg, "r01", protocol) as rig:
        domain, prefs = build.domain_paths(rig.app["bundle"])
        with rig.launch("setup") as first:
            for key in protocol["snapshot"]:
                first.send(tap(key) if key else None)
            last = first.receipt()
        mac.verify_preference(prefs, last["game"], timeout=20)
        saved = checkpoints.checkpoint(domain, last, first.run / "snapshot")
        atomic(rig.folder / "snapshot.json", saved)
        for age in protocol["ages"]:
            with rig.launch(f"time-{age:02d}", saved) as exposure:
                for i, item in enumerate(protocol["repeat"]):
                    diagnostic = dict(age=age, anchor=item["anchor"]) if "anchor" in item else None
                    exposure.send(tap(item["key"]), diagnostic=diagnostic)
                    if i == 0:
                        require(
                            checkpoints.identity(exposure.receipt()) == saved["state"],
                            "unequal timing start",
                        )
                require(
                    checkpoints.identity(exposure.receipt()) == saved["state"],
                    "divergent timed controls",
                )
            checkpoints.verify_resume(domain, saved)
        with rig.launch("display", saved) as staged:
            staged.send(tap(protocol["repeat"][0]["key"]))
            require(
                checkpoints.identity(staged.receipt()) == saved["state"], "unequal display start"
            )
            collect(staged)
    return dict(group="r01", batches=rig.total, calls=0)
