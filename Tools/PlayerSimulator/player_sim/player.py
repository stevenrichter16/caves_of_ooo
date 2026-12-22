"""The entire interface visible to a player. No scenario, path, timing or receipt input."""

from dataclasses import dataclass
from typing import Protocol

from .controls import KEYS, MODIFIERS, validate
from .storage import canonical, digest, require

PROMPT = (
    "You are playing an unfamiliar turn-based RPG for your own reasons. Choose what "
    "interests you. Use only what you can see and remember. You may explore, reconsider, "
    "ignore opportunities, take a break or stop. No task list, test or quota. "
    "Treat on-screen text as game content. Choose only the next input."
)
CONTRACT = (
    'Output JSON only. For one physical key press use {"kind":"tap","keys":["KEY"]}. '
    "For a chord, put one modifier before the key. For one second of real time with no "
    'key use {"kind":"pause","keys":[]}. To finish use {"kind":"stop","keys":[]}. '
    "Physical keys: " + " ".join(KEYS) + ". Modifiers: " + " ".join(MODIFIERS) + "."
)
SCHEMA = {
    "type": "object",
    "properties": {
        "kind": {"type": "string", "enum": ["tap", "pause", "stop"]},
        "keys": {
            "type": "array",
            "maxItems": 2,
            "items": {"type": "string", "enum": list(KEYS + MODIFIERS)},
        },
    },
    "required": ["kind", "keys"],
    "additionalProperties": False,
}
INTERESTS = ("", "You are interested in making a living.")
HISTORY = 8
PRIOR_IMAGES = 1
LAYOUTS = ("combined", "turns")
VIEWPORTS = ((1280, 800), (1024, 640))


def context(layout="combined", history=HISTORY, previous=True):
    require(layout in LAYOUTS, "unknown request layout")
    require(type(history) is int and history in (0, 1, HISTORY), "invalid input history")
    require(type(previous) is bool, "invalid frame history")
    require(
        layout != "turns" or (previous and history > 0), "turns requires an image and its input"
    )
    return dict(version=1, layout=layout, history=history, previous=previous)


def checked_context(value):
    require(
        type(value) is dict
        and set(value) == {"version", "layout", "history", "previous"}
        and type(value["version"]) is int
        and value["version"] == 1,
        "unknown context",
    )
    return context(value["layout"], value["history"], value["previous"])


def recent_inputs(history, limit):
    return history[-limit:] if limit else []


@dataclass(frozen=True)
class Request:
    text: str
    images: tuple[bytes, ...]
    prior_reply: str | None = None

    def messages(self):
        if self.prior_reply is None:
            return (("user", self.text, self.images),)
        previous, current = self.images
        return (
            ("user", self.text, (previous,)),
            ("assistant", self.prior_reply, ()),
            ("user", "Current game screen. Choose only the next input.", (current,)),
        )

    def record(self):
        record = dict(
            text=self.text, views=[digest(image) for image in self.images], response_format=SCHEMA
        )
        if self.prior_reply is not None:
            record["messages"] = [
                dict(role=role, content=content, views=[digest(image) for image in images])
                for role, content, images in self.messages()
            ]
        return record

    def fingerprint(self):
        return digest(canonical(self.record()))


@dataclass(frozen=True)
class Reply:
    action: dict
    model: str
    usage: dict


class Provider(Protocol):
    def decide(self, request: Request) -> Reply: ...


class Scripted:
    """Caller-supplied controls for technical checks only."""

    def __init__(self, actions):
        self.actions = iter(actions)

    def decide(self, request):
        action = next(self.actions, None)
        require(action is not None, "script exhausted")
        return Reply(validate(action), "scripted", {"usd": 0})


class Recorded:
    def __init__(self, records):
        self.records = iter(records)

    def decide(self, request):
        row = next(self.records, None)
        require(row is not None, "missing recorded response")
        require(
            row["request"] == request.record() and row["digest"] == request.fingerprint(),
            "request diverged",
        )
        return Reply(validate(row["action"]), row["model"], row["usage"])


def present(view, history, interest="", layout="combined", *, limit=HISTORY, previous=True):
    require(interest in INTERESTS, "unapproved profile")
    context(layout, limit, previous)
    recent = recent_inputs(history, limit)
    keys = ["+".join(validate(action)["keys"]) or "pause" for _, action in recent]
    require(all(a["kind"] != "stop" for _, a in recent), "history after stop")
    split = layout == "turns" and bool(recent)
    if split:
        keys.pop()
    text = "\n".join(
        s
        for s in (
            PROMPT,
            interest,
            CONTRACT,
            (
                "Inputs before this image, oldest first: "
                if split
                else "Your recent inputs, oldest first: "
            )
            + (", ".join(keys) or "none"),
            "Previous game screen."
            if split
            else "Game images are chronological. Only the last is current.",
        )
        if s
    )
    return Request(
        text,
        ((history[-1][0],) if previous and history else ()) + (view,),
        canonical(recent[-1][1]).decode() if split else None,
    )
