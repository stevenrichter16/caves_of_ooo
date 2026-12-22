"""Single-flight journal and durable reconciliation. No retry on uncertain delivery."""

import time

from . import pixels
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


def reconcile(directory, launch, n, keys, viewport):
    """Read only. An ack without a complete frame cannot authorize another event."""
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
    frame = safe(directory / f"{n}.png").read_bytes()
    require(digest(frame) == done["sha256"], "wrong screenshot")
    require(done["stable"] is True, "unstable receipt")
    view = normalize(frame, viewport)
    return done, frame, view


class Channel:
    def __init__(self, run, directory, launch, viewport, owner, timeout=30):
        self.run, self.directory, self.launch = run, directory, launch
        self.viewport, self.owner, self.timeout = viewport, owner, timeout
        self.log = run / "decisions.jsonl"
        require(not rows(self.log), "journal exists, reconcile offline")
        self.number = 0
        self.pending = False

    def send(self, action=None, *, quit_game=False):
        require(not self.pending, "ambiguous delivery")
        if action is not None:
            validate(action)
            require(action["kind"] != "stop" and not quit_game, "invalid operation")
        keys = action["keys"] if action else []
        kind = "quit" if quit_game else (action["kind"] if action else "capture")
        n = self.number + 1
        self.number, self.pending = n, True
        ids = [f"{self.launch}.{n}.{i}" for i in range(len(keys))]
        entry = dict(launch=self.launch, batch=n, choice=f"c{n - 1}", key_ids=ids)
        append(self.log, **entry, event="selected", kind=kind, keys=keys)
        published = False
        try:
            self.owner()
            command = self.directory / f"command.{n}"
            for name in (f"done.{n}", f"{n}.png", f"input.{n}", command.name):
                require(not safe(self.directory / name).exists(), "stale command channel")
            require(
                {p.name for p in self.directory.glob("done.*")}
                == {f"done.{i}" for i in range(1, n)},
                "out of order",
            )
            append(self.log, **entry, event="queued")
            published = True
            atomic(command, dict(launch=self.launch, batch=n, kind=kind, keys=keys))
            append(self.log, **entry, event="dispatched")
            deadline = time.monotonic() + self.timeout
            while not safe(self.directory / f"done.{n}").exists():
                require(time.monotonic() < deadline, "completion timeout")
                if not quit_game:
                    self.owner()
                time.sleep(0.025)
            done, raw, view = reconcile(self.directory, self.launch, n, keys, self.viewport)
            if keys:
                seen = read(self.directory / f"input.{n}")
                require(
                    seen["launch"] == self.launch
                    and seen["batch"] == n
                    and seen["keys"] == keys
                    and seen["pressed"]
                    and seen["released"],
                    "unconfirmed input event",
                )
                append(
                    self.log,
                    **entry,
                    event="consumed",
                    level="Unity keyboard only",
                    down=seen["down"],
                    up=seen["up"],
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
                frame=digest(raw),
                view=digest(view),
                effect="unknown",
            )
            append(self.run / "investigator/receipts.jsonl", **entry, receipt=done)
            self.pending = False
            return view
        except BaseException:
            append(
                self.log,
                **entry,
                event="quarantined",
                delivery="unknown" if published else "not_sent",
            )
            raise
