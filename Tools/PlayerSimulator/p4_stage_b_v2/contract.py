"""v4. A numbered recollection has one address in the response, across all operations."""

from dataclasses import dataclass

from campaign2.cognition import memory as m
from campaign2.contract import object_schema
from p4_acquisition import contract as v3
from player_sim import player
from player_sim.storage import Refused, require
from subscription import plan

VERSION = "p4-acquisition-v4"
CELLS = tuple(f"edit{i}" for i in range(1, m.MAX_CHANGES + 1))
PROMPT = v3.PROMPT + (
    " For new impressions alone, edits is an array of learn operations. "
    "With no recollections, use only the array. "
    "To touch existing impressions, edits is an object with edit1, edit2 and edit3. "
    "Each editN is null for no edit, learn at slot 0, or use or revise numbered "
    "recollection N only. The three fields are read in that order."
)
CODES = frozenset(
    {
        "envelope",
        "edit-count",
        "edit-fields",
        "operation",
        "invalid-slot",
        "absent-slot",
        "duplicate-slot",
        "wrong-position",
        "wrong-operation",
        "unsuitable-prediction",
        "invalid-claim",
        "action-shape",
    }
)


def diagnostic(code, index=None, slot=None):
    """Only protocol constants and small ordinals. Never retain a rejected value."""
    require(type(code) is str and code in CODES, "unregistered rejection")
    require(
        index is None or type(index) is int and 1 <= index <= m.MAX_CHANGES + 1,
        "unknown edit index",
    )
    require(
        slot is None or type(slot) is int and 0 <= slot <= m.MAX_CHANGES, "unknown slot"
    )
    return {"code": code, "index": index, "slot": slot}


class Rejected(Refused):
    def __init__(self, code, index=None, slot=None):
        super().__init__(code)
        self.detail = diagnostic(code, index, slot)


def ref(name):
    return {"$ref": "#/$defs/" + name}


@dataclass(frozen=True)
class Update(v3.Update):
    @property
    def schema(self):
        original = super().schema
        if not self.references:
            return original
        # Share the original claim grammar. Only the addressable positions change.
        learn, *touches = original["properties"]["edits"]["items"]["anyOf"]
        definitions = {"learn": learn}
        cells = {}
        for i, name in enumerate(CELLS, 1):
            choices = [{"type": "null"}, ref("learn")]
            for variant in touches:
                props = variant["properties"]
                if i not in props["slot"]["enum"]:
                    continue
                fields = {"op": props["op"], "slot": {"type": "integer", "enum": [i]}}
                for key in props:
                    if key in fields:
                        continue
                    definitions[key] = props[key]
                    fields[key] = ref(key)
                choices.append(object_schema(**fields))
            cells[name] = {"anyOf": choices}
        additions = {"type": "array", "maxItems": m.MAX_CHANGES, "items": ref("learn")}
        result = object_schema(edits={"anyOf": [additions, object_schema(**cells)]})
        result["$defs"] = definitions
        return result


def update(state, pair, action):
    source = v3.update(state, pair, action)
    require(source.text.startswith(v3.PROMPT + "\n"), "changed parent prompt")
    return Update(**dict(vars(source), text=PROMPT + source.text[len(v3.PROMPT) :]))


def wire(req):
    if type(req) is player.Request:
        return v3.wire(req)
    require(
        type(req) is Update
        and req.probe is True
        and req.prior_reply is None
        and len(req.images) == 2,
        "wrong update role",
    )
    body = plan.provider_cache(plan.encode(req))
    require(len(body) <= v3.base.contract.plan.LIMITS["request_bytes"], "request cap")
    return body


def _ordinal(row):
    slot = row.get("slot") if type(row) is dict else None
    return slot if type(slot) is int and 0 <= slot <= m.MAX_CHANGES else None


def decode(req, raw):
    """Check references independently, then re-use v3's exact operation and evidence shape."""
    require(type(req) is Update, "wrong update contract")
    if type(raw) is not dict or raw.keys() != {"edits"}:
        raise Rejected("envelope")
    edits = raw["edits"]
    additions = type(edits) is list
    if additions:
        if len(edits) > m.MAX_CHANGES:
            raise Rejected(
                "edit-count", m.MAX_CHANGES + 1, _ordinal(edits[m.MAX_CHANGES])
            )
        cells = edits
    elif type(edits) is dict and edits.keys() == set(CELLS):
        cells = [edits[name] for name in CELLS]
    else:
        raise Rejected("edit-fields")
    rows, touched = [], set()
    for i, row in enumerate(cells, 1):
        if row is None and not additions:
            continue
        if type(row) is not dict:
            raise Rejected("operation", i)
        slot = _ordinal(row)
        if slot is None:
            raise Rejected("invalid-slot", i)
        if slot > req.references:
            raise Rejected("absent-slot", i, slot)
        if slot in touched:
            raise Rejected("duplicate-slot", i, slot)
        if slot:
            touched.add(slot)
        rows.append((i, slot, row))
    if not additions and not req.references:
        raise Rejected("edit-fields")
    previous = v3.Update(**vars(req))
    rule = previous.schema["properties"]["edits"]["items"]
    for i, slot, row in rows:
        if slot and (additions or i != slot):
            raise Rejected("wrong-position", i, slot)
        if row.get("op") not in (("use", "revise") if slot else ("learn",)):
            raise Rejected("wrong-operation", i, slot)
        if "failure" in row and slot not in req.predictions:
            raise Rejected("unsuitable-prediction", i, slot)
        if not v3.matches(rule, row):
            raise Rejected("invalid-claim", i, slot)
    return v3.decode(previous, {"edits": [row for _, _, row in rows]})
