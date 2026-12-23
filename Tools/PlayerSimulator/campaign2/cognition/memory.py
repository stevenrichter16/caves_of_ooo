"""A deterministic, event-sourced player memory. Only confirmed public pairs enter.

The fixture reader checks an actual rasterized line. It cannot attest the meaning
of a statement, and cannot read general gameplay text. Unsupported inferences
remain explicitly speculative. All edits come from the player side.
"""

import re
from copy import deepcopy
from dataclasses import asdict, dataclass, field
from functools import lru_cache
from io import BytesIO

from PIL import Image, ImageDraw, ImageFont

from player_sim import pixels
from player_sim.controls import validate
from player_sim.origins import Public
from player_sim.storage import canonical, digest, require

from ..contract import VIEW

BANDS = ("unknown", "low", "medium", "high")
BASES = ("genre prior", "statement", "prediction", "inference")
SCOPES = ("this place", "this object", "similar cases", "generally", "unknown")
CONFLICTS = ("none", "exception", "failed prediction", "conflicting statement", "uncertain")
# Closed grammar for player speculation. New subject names and numbers must come
# from the cited, pixel-checked line or the same active proposition.
WORDS = frozenset(
    """a an the here there it they this that these those one other another most any all every
and or but for if when where after before earlier on in at to from with without nearby under by around
as may might can could would should is are was were has have do does did not no never always sometimes
seems seem looks like still again even same similar different unchanged changed applies only something
anything nothing everything someone anyone everyone i my want need enough more less unknown unsure
works work fails helps harm hurt matters gives costs lasts cause causes caused opens stops next
first time now later use try take leave look read ask find return give keep spend reach wait get check
seen seems safer risky hard effort change progress effect result new clue item object action choice
place people route need options available price useful little longer cost too busy possible prefer
good bad opportunity elsewhere easy risky distant current important familiar attached avoid""".split()
)
PRIOR = (
    "Similar objects might work differently",
    "Some actions may have a cost",
    "I might need to look again",
)
TOKEN = re.compile(r"[A-Za-z0-9]+")
TEXT = re.compile(r"[A-Za-z0-9 ,.'?!-]{1,96}")
MAX_CHANGES = 3


def sha(value):
    return digest(canonical(value))


@dataclass(frozen=True)
class Limits:
    active: int = 8
    recall: int = 3
    options: int = 4
    goals: int = 2

    def __post_init__(self):
        require(
            all(type(x) is int for x in asdict(self).values())
            and 1 <= self.recall <= min(3, self.active)
            and self.active <= 8
            and 1 <= self.goals <= min(2, self.options)
            and self.options <= 6,
            "memory bounds",
        )


@dataclass(frozen=True)
class Origin:
    life: str
    snapshot: str
    funding: str

    def __post_init__(self):
        require(
            all(type(v) is str and re.fullmatch("[a-f0-9]{64}", v) for v in asdict(self).values()),
            "invalid life binding",
        )


def line(text):
    require(
        type(text) is str and TEXT.fullmatch(text) and text.strip() == text and TOKEN.search(text),
        "line syntax",
    )
    image = Image.new("RGB", (1168, 44), (28, 36, 46))
    draw = ImageDraw.Draw(image)
    font = ImageFont.load_default(size=19)
    require(draw.textlength(text, font=font) < 1136, "line too wide")
    draw.text((12, 9), text, font=font, fill=(247, 245, 238))
    return image


def rectangle(index):
    require(type(index) is int and 0 <= index < 12, "line index")
    return (56, 64 + 52 * index, 1224, 108 + 52 * index)


@lru_cache(maxsize=6)
def render(*texts):
    """Synthetic public fixture, with no ancillary PNG data or private text."""
    frame = Image.new("RGB", VIEW, (17, 22, 29))
    for i, text in enumerate(texts):
        frame.paste(line(text), rectangle(i))
    stream = BytesIO()
    frame.save(stream, "PNG", compress_level=3)
    return stream.getvalue()


@lru_cache(maxsize=4)
def rgb(data):
    return pixels.decode(data, VIEW)[1]


def evidence(record, before, after, n):
    require(
        type(record) is dict
        and set(record) == {"source", "index", "quote", "image"}
        and record["source"] in ("before", "after"),
        "unavailable evidence",
    )
    source = before if record["source"] == "before" else after
    require(record["image"] == digest(source), "wrong or future frame")
    patch = Image.frombytes("RGB", VIEW, rgb(source)).crop(rectangle(record["index"]))
    require(line(record["quote"]).tobytes() == patch.tobytes(), "unverified quotation")
    return dict(record, step=n)


def quote(frame, text, index=0, source="after"):
    return dict(image=digest(frame), index=index, quote=text, source=source)


def vocabulary(text):
    return set(TOKEN.findall(text.lower()))


def grounded(text, terms):
    require(
        type(text) is str
        and TEXT.fullmatch(text)
        and text.strip() == text
        and vocabulary(text)
        and vocabulary(text) <= terms | WORDS,
        "unseen or invalid expression",
    )
    return text


def number(value):
    require(type(value) is int and 1 <= value <= 9999, "invalid state reference")
    return value


def exact(data, keys):
    require(type(data) is dict and set(data) == set(keys.split()), "unknown state fields")


def trim(records, limit):
    if len(records) <= limit:
        return None
    key = min(records, key=lambda k: (records[k]["last_use"], records[k]["latest"]["step"], k))
    del records[key]
    return key


def change_belief(state, entry, pair, n):
    op = entry["op"]
    ref = number(entry["ref"])
    prior = state.beliefs.get(ref)
    if op in ("use", "forget"):
        exact(entry, "op ref")
        require(prior, "missing proposition")
        if op == "forget":
            del state.beliefs[ref]
        else:
            prior["last_use"] = n
        return
    exact(entry, "op ref scope basis proposition confidence competing conflict evidence")
    basis, scope = entry["basis"], entry["scope"]
    grade, conflict = entry["confidence"], entry["conflict"]
    require(
        basis in BASES and scope in SCOPES and grade in BANDS and conflict in CONFLICTS,
        "belief type",
    )
    require(
        (prior and op == "revise")
        or (op == "learn" and ref == state.next_belief and conflict == "none"),
        "unassigned proposition",
    )
    if not prior:
        state.next_belief += 1
    terms = set(prior["terms"]) if prior else set()
    if basis == "genre prior":
        require(
            not prior
            and entry["proposition"] in PRIOR
            and entry["evidence"] is None
            and grade in BANDS[:2],
            "specific prior",
        )
        witness = dict(step=n, source="prior")
        terms.update(vocabulary(entry["proposition"]))
    else:
        witness = evidence(entry["evidence"], *pair, n)
        terms.update(vocabulary(witness["quote"]))
    if basis == "statement":
        require(entry["proposition"] == witness["quote"], "statement must be verbatim")
    else:
        require(grade in BANDS[:2], "unsupported confidence")
    if conflict != "none":
        require(
            prior
            and grade in BANDS[:2]
            and witness != prior["latest"]
            and (conflict != "failed prediction" or prior["basis"] == "prediction"),
            "unsupported conflict",
        )
    claim = grounded(entry["proposition"], terms)
    require(len(terms) <= 64, "vocabulary exceeded")
    competing = grounded(entry["competing"], terms)
    # Full revision history is in the append-only transition stream. Keep only
    # a bounded tail active, never insert the old wording in the selector.
    revisions = list(prior["revisions"]) if prior else []
    revisions.append(
        dict(step=n, basis=basis, assertion=claim, confidence=grade, conflict=conflict, at=witness)
    )
    state.beliefs[ref] = dict(
        proposition=claim,
        scope=scope,
        confidence=grade,
        basis=basis,
        speculative=basis != "statement",
        first=prior["first"] if prior else witness,
        latest=witness,
        competing=competing,
        contradiction=conflict if conflict != "none" else (prior or {}).get("contradiction"),
        revisions=revisions[-4:],
        last_use=n,
        terms=sorted(terms),
    )
    trim(state.beliefs, state.limits.active)


@dataclass
class State:
    limits: Limits
    beliefs: dict = field(default_factory=dict)
    options: dict = field(default_factory=dict)
    goals: dict = field(default_factory=dict)
    next_belief: int = 1
    next_option: int = 1

    def fingerprint(self):
        return sha(asdict(self))

    def apply(self, edits, pair, n):
        require(type(edits) is list and len(edits) <= MAX_CHANGES, "too many updates")
        for entry in edits:
            require(type(entry) is dict and "op" in entry and "ref" in entry, "invalid update")
            if entry["op"] in ("learn", "revise", "forget", "use"):
                change_belief(self, entry, pair, n)
            else:
                from .priorities import change_option

                change_option(self, entry, pair, n)


class Life:
    """Append intent only for a confirmed delivery. Commit state in a second step.

    A crash after intent replays the already recorded update without a selector,
    keyboard, mutable provider or any opportunity to choose new wording.
    """

    def __init__(self, origin, first, limits=Limits()):
        require(
            type(origin) is Origin and type(limits) is Limits and type(first) is bytes,
            "unbound life",
        )
        rgb(first)
        self.origin = origin
        self.state = State(limits)
        self.header = dict(
            schema=1, origin=asdict(origin), first=digest(first), limits=asdict(limits)
        )
        self.records = []
        self.views = {digest(first): first}
        self.current = Public(None, first, ())
        self.pending = None
        self.step = 0

    @property
    def head(self):
        return sha(self.records[-1]) if self.records else sha(self.header)

    def ready(self):
        require(not self.pending, "uncommitted update")
        state = (
            self.records[-1]["state"] if self.records else State(self.state.limits).fingerprint()
        )
        require(
            self.state.fingerprint() == state
            and self.header["origin"] == asdict(self.origin)
            and self.header["limits"] == asdict(self.state.limits),
            "unexpected revision",
        )
        recent = self.records[-16::2]
        require(
            self.step * 2 == len(self.records)
            and digest(self.current.current)
            == (recent[-1]["after"] if recent else self.header["first"])
            and self.current.actions == tuple(r["action"] for r in recent)
            and (digest(self.current.previous) if self.current.previous else None)
            == (recent[-1]["before"] if recent else None),
            "public history mismatch",
        )
        return self.current

    def begin(self, decision, delivered, new, edits):
        self.ready()
        require(
            validate(decision) == validate(delivered)
            and delivered["kind"] != "stop"
            and type(new) is bytes,
            "unconfirmed action",
        )
        rgb(new)
        pair = (self.current.current, new)
        step = self.step + 1
        proposed = deepcopy(self.state)
        proposed.apply(edits, pair, step)
        row = dict(
            event="intent",
            previous=self.head,
            step=step,
            before=digest(pair[0]),
            after=digest(new),
            action=deepcopy(delivered),
            prior=self.state.fingerprint(),
            updates=deepcopy(edits),
        )
        self.records.append(row)
        self.views[digest(new)] = new
        self.pending = (self.head, proposed)

    def commit(self):
        require(self.pending and self.pending[0] == self.head, "missing or altered intent")
        row = self.records[-1]
        require(self.state.fingerprint() == row["prior"], "edited state")
        self.state = self.pending[1]
        self.current = Public(
            self.current.current,
            self.views[row["after"]],
            (*self.current.actions, deepcopy(row["action"]))[-8:],
        )
        self.step += 1
        self.records.append(
            dict(event="commit", step=self.step, previous=self.head, state=self.state.fingerprint())
        )
        self.pending = None

    def record(self, decision, delivered, new, edits):
        self.begin(decision, delivered, new, edits)
        self.commit()

    def archive(self):
        return deepcopy(dict(header=self.header, events=self.records))

    @classmethod
    def restore(cls, origin, archive, frames, head, *, finish_pending=False):
        exact(archive, "header events")
        h = archive["header"]
        require(h["origin"] == asdict(origin) and h["first"] in frames, "wrong life or checkpoint")
        result = cls(origin, frames[h["first"]], Limits(**h["limits"]))
        require(result.header == h, "changed header")
        for item in archive["events"]:
            require(item["previous"] == result.head, "event order")
            if item["event"] == "intent":
                require(item["after"] in frames, "missing presentation")
                result.begin(item["action"], item["action"], frames[item["after"]], item["updates"])
            else:
                result.commit()
            require(result.records[-1] == item, "state replay differs")
        require(
            result.head == head and set(result.views) == set(frames), "altered or unreferenced life"
        )
        if result.pending and finish_pending:
            result.commit()
        return result
