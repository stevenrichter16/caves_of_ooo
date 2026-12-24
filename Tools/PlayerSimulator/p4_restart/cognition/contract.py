"""Bind the two displayed memory projections and the wire grammar to the same slots."""

from dataclasses import dataclass

from campaign2.cognition import memory as m
from campaign2.contract import object_schema
from phase4 import contract as first
from phase4 import retrieval
from player_sim.storage import canonical, require

decision = first.decision
enum = first.enum
PROMPT = first.PROMPT + (
    " The recollections array is the complete numbered list. When empty there are no "
    "numbered slots. Only learn at 0 or no change is possible then. Use a numbered slot "
    "at most once per update. Enter details under new for learn or change for revise. "
    "For statement give the exact quote once as the entire impression. Use counter for "
    "a conflicting statement and failure only for a failed earlier prediction. "
    "Use unknown for a missing alternative. Omit edits you cannot express."
)
TEXT = {
    "type": "string",
    "maxLength": 96,
    "pattern": "^[A-Za-z0-9]([A-Za-z0-9 ,.'?!-]*[A-Za-z0-9,.'?!-])?$",
}
QUOTE = dict(TEXT, pattern="^([A-Za-z0-9]([A-Za-z0-9 ,.'?!-]*[A-Za-z0-9,.'?!-])?)?$")
LOW = m.BANDS[:2]


def details(learn, *, failed=False, counter=False):
    normal = ("none",) if learn else tuple(c for c in m.CONFLICTS if c != "failed prediction")

    # A failed prediction can only refer to a prior prediction. The reducer also
    # requires the after view and actual weakening.
    def body(bases, sides, *, statement=False, prior=False):
        fields = {
            "basis": enum(bases),
            "scope": enum(m.SCOPES),
            "source": enum(sides),
            "confidence": enum(m.BANDS if statement and not (failed or counter) else LOW),
            "competing": enum(("unknown",)) if prior else TEXT,
            "conflict": enum(("none",) if statement else normal),
            "quote": enum(("",)) if prior else (TEXT if statement else QUOTE),
        }
        if failed:
            fields.update(
                conflict=enum(("failed prediction",)),
                source=enum(("after",)),
                confidence=enum(("unknown",)),
            )
        elif counter:
            fields["conflict"] = enum(normal[1:])
        if not statement:
            fields["proposition"] = TEXT
        return object_schema(**fields)

    both = ("before", "after")
    if counter:
        return body(("statement",), both, statement=True)
    variants = [
        body(("statement",), both, statement=True),
        body(("observation",), ("after",)),
        body(("inference", "prediction", "speculation"), both),
    ]
    if learn:
        variants.append(body(("genre prior",), ("prior",), prior=True))
    return {"anyOf": variants}


def numbers(values):
    return {"type": "integer", "enum": list(values)}


@dataclass(frozen=True)
class Update(first.Update):
    references: int = 0
    predictions: tuple = ()

    @property
    def schema(self):
        require(type(self.references) is int and 0 <= self.references <= 3, "wrong slot count")
        learn = object_schema(op=enum(("learn",)), slot=numbers([0]), new=details(True))
        items = learn
        if self.references:
            shown = numbers(range(1, self.references + 1))
            revise = object_schema(op=enum(("revise",)), slot=shown, change=details(False))
            counter = object_schema(
                op=enum(("revise",)), slot=shown, counter=details(False, counter=True)
            )
            touch = object_schema(op=enum(("use", "forget")), slot=shown)
            branches = [learn, revise, counter, touch]
            if self.predictions:
                branches.append(
                    object_schema(
                        op=enum(("revise",)),
                        slot=numbers(self.predictions),
                        failure=details(False, failed=True),
                    )
                )
            items = {"anyOf": branches}
        return object_schema(edits={"type": "array", "maxItems": m.MAX_CHANGES, "items": items})


def update(state, pair, confirmed):
    old = first.update(state, pair, confirmed)
    shown = first.recall(state).get("recollections", [])
    require(len(shown) == len(retrieval.positions(state)), "inconsistent projection")
    predictions = tuple(n for n, p in enumerate(shown, 1) if p["basis"] == "prediction")
    data = {"input": confirmed, "recollections": shown}
    return Update(
        PROMPT + "\n" + canonical(data).decode(),
        old.images,
        probe=True,
        references=len(shown),
        predictions=predictions,
    )


def edits(value, references):
    """Same flat journal and proofs as v1, checked against actual availability."""
    require(type(references) is int and 0 <= references <= 3, "bad count")
    first.edits(value, max(1, references))
    touched = set()
    for row in value["edits"]:
        slot = row["slot"]
        require(slot <= references and slot not in touched, "absent or repeated slot")
        if slot:
            touched.add(slot)
    return value


def decode(req, value):
    """Losslessly expand the wire representation. No correction or slot substitution."""
    m.exact(value, "edits")
    rows = value["edits"]
    require(type(rows) is list and len(rows) <= m.MAX_CHANGES, "update count")
    result = []
    for r in rows:
        require(type(r) is dict, "bad operation")
        op = r.get("op")
        if op in ("learn", "revise"):
            key = (
                "new"
                if op == "learn"
                else next((k for k in ("counter", "failure") if k in r), "change")
            )
            m.exact(r, "op slot " + key)
            fields = r[key]
            require(type(fields) is dict, "bad details")
            statement = fields.get("basis") == "statement"
            m.exact(
                fields,
                "basis scope source confidence competing conflict quote"
                + ("" if statement else " proposition"),
            )
            row = dict(fields, op=op, slot=r["slot"])
            if statement:
                row["proposition"] = row["quote"]
            require(
                (op == "learn" or row["basis"] != "genre prior")
                and (op == "revise" or row["conflict"] == "none")
                and (
                    row["basis"] != "genre prior"
                    or (not row["quote"] and row["competing"] == "unknown")
                )
                and (row["confidence"] in LOW or (statement and row["conflict"] == "none"))
                and (key == "counter")
                == (statement and row["conflict"] not in ("none", "failed prediction"))
                and (key == "failure") == (row["conflict"] == "failed prediction")
                and (
                    key != "failure"
                    or (row["slot"] in req.predictions and row["confidence"] == "unknown")
                ),
                "ineligible edit",
            )
        else:
            require(op in ("use", "forget"), "unknown touch")
            row = r
        result.append(row)
    return edits({"edits": result}, req.references)


def wire(req):
    if type(req) is not Update:
        return first.wire(req)
    require(req.probe is True and req.prior_reply is None and len(req.images) == 2, "wrong role")
    payload = first.plan.provider_cache(first.plan.encode(req))
    require(len(payload) <= first.contract.plan.LIMITS["request_bytes"], "request cap")
    return payload
