"""Disposable driver imitation for transport integration tests. No real game or key."""

from contextlib import contextmanager
from functools import lru_cache

from player_sim import mac, transport
from player_sim.storage import append, atomic, digest, new_dir, now, read, safe, uid

from . import contract, scripts


@lru_cache(maxsize=2)
def picture(other):
    p = contract.pilot()
    return p.previous if other else p.current


def frame(n, keys=(), *, ui="Normal", op="", launch="fixture", frozen=False, other=False):
    view = picture(other)
    at = n * 2.0
    visual = dict(
        at=at,
        ui=ui,
        sha256=digest(view),
        tick=10,
        guide=False,
        pause=False,
        journal=-1,
        drops=False,
        wet=False,
        stable=True,
        saving=False,
        effect=False,
        readyTurn=True,
    )
    wait = dict(
        version=2,
        start=at - 0.5,
        deadline=at + 7.5,
        captured=at,
        elapsed=0.5,
        sawSave=False,
        sawEffect=False,
        sawTurn=False,
        reason="none",
        status="settled",
    )
    meta = dict(launch=launch, batch=n, ui=ui, tick=10, sha256=digest(view))
    r = dict(
        **meta,
        visual=visual,
        wait=wait,
        keys=list(keys),
        status="driver_completed",
        clock=at + 0.125,
        stable=True,
        pending=False,
        fx=False,
        turn=True,
        hp=10,
        seed=42,
        build="test",
        game="0" * 32,
        character="a",
        slot=0,
        zone="fixture",
        inventory=[],
        pools=[],
        drams=0,
        x=0,
        y=0,
        lastGame="",
        settings="fixture",
    )
    e = dict(
        **meta,
        ready=True,
        readOnly=True,
        seed=241,
        cursor=0,
        items=[],
        reader=False,
        hasHandler=False,
        hasDialogue=ui == "DialogueOpen",
        dialogue=dict(revealing=True, count=4, total=80, at=at + 0.1),
        map="1" * 64,
        schedule="2" * 64,
        rng="3" * 64,
        nearby="actor",
        boot=False,
        death=False,
        frozen=frozen,
        setup=op,
        notes=[],
        target="",
        services=[],
    )
    return scripts.Frame(r, e, view)


class Camera:
    """Produce the exact file protocol for a tiny synthetic environment."""

    def __init__(self, directory, launch):
        self.n = 0
        self.frozen = False
        self.directory = directory
        self.launch = launch

    def poll(self):
        n = self.n + 1
        d = self.directory
        p = d / f"command.{n}"
        if not safe(p).exists():
            return
        self.n = n
        command = read(p)
        setup = d / f"setup.{n}"
        op = read(setup)["kind"] if setup.exists() else ""
        self.frozen |= op == "start"
        ui = "AwaitingTalkDirection" if op == "start" else "Normal"
        f = frame(n, command["keys"], launch=self.launch, ui=ui, op=op, frozen=self.frozen)
        r = f.receipt
        if command["keys"]:
            pre = dict(r["visual"], at=n * 2 - 1.25)
            atomic(d / f"before.{n}.png", f.view)
            atomic(
                d / f"input.{n}",
                dict(
                    launch=self.launch,
                    batch=n,
                    keys=command["keys"],
                    tick=10,
                    ui=ui,
                    pressed=True,
                    released=True,
                    queued=n * 2 - 1.1,
                    down=n * 2 - 1,
                    up=n * 2 - 0.75,
                    before=pre,
                ),
            )
        atomic(d / f"{n}.png", f.view)
        if n > 1:
            atomic(d / f"evidence.{n}", f.evidence)
        atomic(d / f"done.{n}", r)


@contextmanager
def game(root, name):
    run = mac.new_run(root, name)
    launch = uid()
    d = new_dir(run / "investigator" / launch)
    info = dict(launch=launch, width=1280, height=800, muted=True, batch=False)
    data = dict(schema=1, run=run.name, utc=now(), keys=str(d), info=info)
    atomic(d / "launch.json", data)
    atomic(d / "ready", dict(info, pid=1))
    atomic(d / "background", f"1 {launch}".encode())
    append(run / "launches.jsonl", event="start", pid=1, **data)
    cam = Camera(d, launch)

    class Channel(transport.Channel):
        def _send(self, action, kind, diagnostic):
            # Simulate a second process receiving the published command,
            # including shutdown, without creating a thread or process.
            from unittest.mock import patch

            def submit(path, data):
                atomic(path, data)
                if path.parent == d and path.name.startswith("command."):
                    cam.poll()

            with patch.object(transport, "atomic", submit):
                return super()._send(action, kind, diagnostic)

    channel = Channel(run, d, launch, contract.VIEW, lambda: None)
    channel.send()
    yield channel
    channel.send(quit_game=True)
    append(run / "launches.jsonl", event="exit", pid=1, code=0)


def simulate(job):
    """Exercise each script with assigned effects, without game or plan access."""
    n = 1
    moved = False

    def take(act, op, argument, sync):
        nonlocal n, moved
        n += 1
        key = act["keys"][-1] if act else ""
        moved |= op == "move"
        ui = "Normal"
        if n > 3:
            if key == "C":
                ui = "AwaitingTalkDirection" if n == 4 else "DialogueOpen"
            if key in ("Enter", "Numpad7"):
                ui = "WorldActionMenuOpen"
            if key in ("G", "DownArrow"):
                ui = "PickupOpen"
            if key == "D":
                ui = "TradeOpen"
        f = frame(n, [key] if key else [], ui=ui)
        f.evidence.update(
            items=["c|Chat|chat", "x|Examine|examine"],
            notes=["moved|True|person"],
            target="rock" if moved else "person",
            cursor=int(key == "DownArrow"),
            gridX=2,
            gridY=0,
            services=["fixture"],
            focus="2,0",
            reader=True,
        )
        return f

    return scripts.script(job, take)
