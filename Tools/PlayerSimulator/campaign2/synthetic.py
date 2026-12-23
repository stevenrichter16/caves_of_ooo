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
def game(root, name, *, product=None):
    run = mac.new_run(root, name) if product is None else root / name
    launch = uid()
    d = new_dir(run / "investigator" / launch)
    info = dict(launch=launch, width=1280, height=800, muted=True, batch=False)
    data = dict(schema=1, run=run.name, utc=now(), keys=str(d), info=info)
    if product:
        # Fixture-only identity in the same temporary directory as the run.
        info.update(bundle=product["bundle"], root=str(root / "domain"))
        data.update(build=product, resume=None)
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
            if job.scenario == "w2" and key == "F1":
                ui = "AnnouncementOpen"
            if job.scenario == "w2" and key == "Escape":
                ui = "PickupOpen"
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


class Tape:
    """Synthetic responses only. Parse the same framed completion and validate the wire."""

    def __init__(self, book):
        self.book = book
        self.vault = book.vault
        self.selected = book.store.selected
        self.choices = {}
        self.failed = set()

    def ready(self):
        return None

    unchanged = ready


def runner(book, cap):
    from player_sim.controls import tap
    from player_sim.storage import canonical, require
    from subscription import network, stream

    from . import dispatch, plan

    class Mock(network.Connection):
        def prepare(self):
            self.account.ready()

        def generate(self, req, wire, seconds, *, provider_cache, validator):
            require(
                self.account.book is book
                and provider_cache is True
                and seconds == 90
                and book.pending
                and validator == contract.answer,
                "unexpected transport",
            )
            slot = plan.BY_ID[book.pending]
            require(digest(wire) == book.attempts[slot.id]["body"], "synthetic wire changed")
            if slot.id in self.account.failed:
                return dict(fault="quota")
            reply = tap("B")
            if slot.role == "change":
                reply = dict(answer="cannot tell")
            elif slot.role == "crop":
                reply = dict(identity="cannot tell", stage="cannot tell")
            elif slot.block == 3:
                if "then" in req.schema["properties"]:
                    reply["then"] = []
                if "intention" in req.schema["properties"]:
                    reply["intention"] = ""
            reply = self.account.choices.get(slot.id, reply)
            body = dict(
                model=plan.PLAN["model"],
                status="completed",
                store=False,
                service_tier="default",
                usage=dict(input_tokens=3068, output_tokens=12, total_tokens=3080),
                reasoning=dict(effort="low"),
                output=[
                    dict(
                        type="message",
                        role="assistant",
                        content=[dict(type="output_text", text=canonical(reply).decode())],
                    )
                ],
            )
            raw = (
                b"event: response.completed\ndata: "
                + canonical(dict(type="response.completed", response=body))
                + b"\n\n"
            )
            return stream.parse(req, raw, provider_cache=True, validator=validator)

    return dispatch.Runner(book, cap, Mock(Tape(book)))


class Sequence:
    """In-memory bridge for a public controller rehearsal. Contains no game rules."""

    frozen = True

    def __init__(self, *, change_at=None, death_at=None):
        self.entries = [frame(1), frame(2)]
        self.change_at, self.death_at = change_at, death_at

    def take(self, action):
        from player_sim.controls import validate

        n = len(self.entries) + 1
        f = frame(n, validate(action)["keys"], other=n == self.change_at)
        f.evidence["death"] = n == self.death_at
        self.entries.append(f)
        return f

    def frame(self, n):
        return self.entries[n - 1]

    @staticmethod
    def setup(job):
        from player_sim.controls import tap

        return dict(
            available=True,
            proof=dict(permitted_history=[tap("Numpad7")] if job.scenario == "neighbor" else []),
            marks=dict(exposure=2, previous=1),
        )


def art():
    from PIL import Image, ImageDraw

    from . import attention, stimuli

    dark = Image.new("RGB", contract.VIEW, (22, 22, 31))
    still = dark.copy()
    stroke = ImageDraw.Draw(still)
    stroke.rectangle((60, 230, 900, 400), fill=(60, 83, 90))
    stroke.rectangle((1000, 615, 1100, 623), fill=(200, 190, 188))
    motion = still.copy()
    brush = ImageDraw.Draw(motion)
    for x in range(0, 920, 80):
        brush.line((x, 81, x - 2, 97), fill=(20, 88, 91), width=2)
    out, details = {}, {}
    for setting, box in (("direction", [950, 600, 1250, 636]), ("context", [40, 215, 920, 420])):
        cells, meta = stimuli.compose(
            setting, box, *(attention.png(v) for v in (dark, still, motion))
        )
        out.update(cells)
        details[setting] = meta
    return out, details
