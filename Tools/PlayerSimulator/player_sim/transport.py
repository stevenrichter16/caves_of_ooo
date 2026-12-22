"""Single-flight journal and durable reconciliation. No retry on uncertain delivery."""

import time

from . import pixels, settlement
from .controls import normalize, validate
from .storage import append, atomic, digest, read, require, rows, safe


def check_ready(directory, expected):
    for p in directory.iterdir():
        safe(p)
        require(
            p.name
            in {
                "ready",
                "background",
                "player.log",
                "output.log",
                "launch.json",
                "player-prev.log",
            },
            "stale output",
        )
    require(read(directory / "ready") == expected, "wrong identity, PID, viewport or launch")


def completion(directory, launch, n, keys, viewport):
    """Read the primary evidence even if the game is still busy."""
    found = {p.name for p in directory.glob("done.*")}
    require(found == {f"done.{i}" for i in range(1, n + 1)}, "unexpected completion set")
    done = read(directory / f"done.{n}")
    require(
        done["batch"] == n
        and done["launch"] == launch
        and done["keys"] == keys
        and done["status"] == "driver_completed",
        "mismatched completion",
    )
    with safe(directory / f"{n}.png").open("rb") as stream:
        frame = stream.read(pixels.MAX_BYTES + 1)
    require(digest(frame) == done["sha256"], "wrong screenshot")
    view = normalize(frame, viewport)
    return done, frame, view


def reconcile(directory, launch, n, keys, viewport):
    result = completion(directory, launch, n, keys, viewport)
    settlement.settled(result[0])
    return result


def keyboard(directory, launch, n, keys, viewport, previous, until):
    event = read(directory / f"input.{n}")
    before = event["before"]
    require(
        event["launch"] == launch
        and event["batch"] == n
        and event["keys"] == keys
        and event["pressed"] is True
        and event["released"] is True
        and before["tick"] == event["tick"]
        and before["ui"] == event["ui"]
        and before["stable"] is True
        and all(
            settlement.valid_time(t)
            for t in (before["at"], event["queued"], event["down"], event["up"])
        )
        and previous <= before["at"] <= event["queued"] <= event["down"] <= event["up"] <= until,
        "unconfirmed input event",
    )
    with safe(directory / f"before.{n}.png").open("rb") as stream:
        data = stream.read(pixels.MAX_BYTES + 1)
    require(digest(data) == before["sha256"], "pre-dispatch image mismatch")
    pixels.decode(data, viewport, delivered=False)
    return event


class Channel:
    def __init__(self, run, directory, launch, viewport, owner, timeout=30):
        self.run, self.directory, self.launch = run, directory, launch
        self.viewport, self.owner, self.timeout = viewport, owner, timeout
        self.log = run / "decisions.jsonl"
        require(not rows(self.log), "journal exists, reconcile offline")
        self.number = 0
        self.pending = False
        self.blocked = self.observed = self.closed = False
        self.previous = 0.0

    def observe_once(self):
        """A quarantined, acknowledged wait permits one explicit zero-key observation."""
        require(self.blocked and not self.observed, "follow-up unavailable")
        self.observed = True
        return self._send(None, "observe", {})

    def send(self, action=None, *, quit_game=False, diagnostic=None):
        require(not self.blocked or quit_game, "run quarantined")
        if action is not None:
            validate(action)
            require(action["kind"] != "stop" and not quit_game, "invalid operation")
        kind = "quit" if quit_game else (action["kind"] if action else "capture")
        if diagnostic is not None:
            from .diagnostic_controls import validate_schedule

            validate_schedule(diagnostic, kind)
        return self._send(action, kind, diagnostic or {})

    def _send(self, action, kind, diagnostic):
        require(not self.pending, "ambiguous delivery")
        require(not self.closed, "closed channel")
        quit_game = kind == "quit"
        self.closed = quit_game
        keys = action["keys"] if action else []
        n = self.number + 1
        self.number, self.pending = n, True
        ids = [f"{self.launch}.{n}.{i}" for i in range(len(keys))]
        entry = dict(launch=self.launch, batch=n, choice=f"c{n - 1}", key_ids=ids)
        extra = {"diagnostic": diagnostic} if diagnostic else {}
        append(self.log, **entry, event="selected", kind=kind, keys=keys, protocol=2, **extra)
        published = False
        try:
            self.owner()
            command = self.directory / f"command.{n}"
            for name in (f"done.{n}", f"{n}.png", f"input.{n}", f"before.{n}.png", command.name):
                require(not safe(self.directory / name).exists(), "stale command channel")
            require(
                {p.name for p in self.directory.glob("done.*")}
                == {f"done.{i}" for i in range(1, n)},
                "out of order",
            )
            append(self.log, **entry, event="queued")
            published = True
            atomic(command, dict(launch=self.launch, batch=n, kind=kind, keys=keys, **extra))
            append(self.log, **entry, event="dispatched")
            deadline = time.monotonic() + self.timeout + diagnostic.get("age", 0)
            while not safe(self.directory / f"done.{n}").exists():
                require(time.monotonic() < deadline, "completion timeout")
                if not quit_game:
                    self.owner()
                time.sleep(0.025)
            late = time.monotonic() >= deadline
            done, raw, view = completion(self.directory, self.launch, n, keys, self.viewport)
            status = settlement.classify(done)
            if status != "unknown":
                require(self.previous <= done["wait"]["start"], "wait predates previous frame")
                if (self.directory / "launch.json").is_file():
                    require("visual" in done, "missing final capture")
            if keys:
                seen = keyboard(
                    self.directory,
                    self.launch,
                    n,
                    keys,
                    self.viewport,
                    self.previous,
                    done["wait"]["start"] if status != "unknown" else done["clock"],
                )
                append(
                    self.log,
                    **entry,
                    event="consumed",
                    level="Unity keyboard only",
                    down=seen["down"],
                    up=seen["up"],
                    before=seen["before"]["sha256"],
                )
            for name, data in (("frames", raw), ("views", view)):
                path = self.run / name / (digest(data) + ".png")
                if not safe(path).exists():
                    atomic(path, data)
                require(digest(path.read_bytes()) == digest(data), "corrupt frame")
            append(
                self.log,
                **entry,
                event="driver_completed",
                transform=pixels.VERSION,
                readiness=status,
                gate=settlement.gate(done),
                late=late,
                frame=digest(raw),
                view=digest(view),
                effect="unknown",
            )
            append(self.run / "investigator/receipts.jsonl", **entry, receipt=done)
            self.previous = done["clock"]
            self.pending = False
            if late or status != "settled":
                self.blocked = True
                if late or status == "unknown":
                    self.observed = True
                append(
                    self.log,
                    **entry,
                    event="quarantined",
                    delivery="confirmed" if keys else "no input",
                    readiness=status,
                    late=late,
                )
                require(not late, "late completion")
                settlement.settled(done)
            return view
        except BaseException:
            if not self.pending:
                raise
            append(
                self.log,
                **entry,
                event="quarantined",
                delivery="unknown" if published else "not_sent",
            )
            raise
