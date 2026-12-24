"""Ground compact player edits in a confirmed, player-visible pair. No game rules."""

import os
import re
import shutil
import subprocess
from contextvars import ContextVar
from copy import deepcopy
from dataclasses import asdict
from functools import lru_cache

from PIL import Image

from campaign2.cognition import memory as m
from player_sim.pixels import fingerprint
from player_sim.storage import Refused, digest, require

from . import contract, retrieval
from .retrieval import positions

_RESTORING = ContextVar("verifying original journal", default=False)


class Uncorroborated(Refused):
    """A well-formed note whose wording cannot be tied to the permitted experience."""


# Generic descriptions, never names, prices, subjects, bindings or successful sequences.
COMMON = m.WORDS | m.vocabulary(
    "be been being were would will mine their they them ours its his her which who what why when how "
    "objects differently some actions again key keys pressed pressing press then input using "
    "screen visible text appears appeared disappears disappeared open opened closed opens closes menu "
    "select selected selection shows showed show see saw looks seems result different same stays "
    "stayed moved moves move near far left right up down side first second mode direction directions "
    "change changes seem seems more fewer less got goes back go away small large color red green "
    "blue yellow white black light dark icon mark may might could try expected instead did failed "
    "similar shape symbol message choice number above below together here around effect working "
    "early late soon already until while once twice across between matter"
)


@lru_cache(maxsize=2)
def _ocr(frame):
    """Optional local English corroboration, never a source of suggestions or corrections."""
    m.rgb(frame)
    binary = shutil.which("tesseract")
    require(binary and os.path.isabs(binary), "no local OCR")
    try:
        read = subprocess.run(
            [binary, "stdin", "stdout", "--psm", "11", "-l", "eng"],
            input=frame,
            stdout=subprocess.PIPE,
            stderr=subprocess.DEVNULL,
            check=True,
            env={"OMP_THREAD_LIMIT": "1", "LC_ALL": "C"},
            timeout=10,
        )
    except (OSError, subprocess.SubprocessError) as error:
        raise Refused("unavailable local OCR") from error
    return tuple(read.stdout.decode("utf-8").splitlines())


def attest(pair, edit, *, native=False):
    """Only a proposed quotation is checked. No recognized text is sent to the player."""
    if edit["op"] in ("use", "forget") or edit["source"] == "prior":
        return None
    source, quote = edit["source"], edit["quote"]
    frame = pair[int(source == "after")]
    proof = {"source": source, "image": digest(frame), "quote": quote}
    if not quote:
        return dict(proof, index=-1, method="visual")
    if native == "recorded":
        # Two complete local OCR lines, bound to RGB (not a platform's PNG encoder).
        # The lookup can only check a proposed quotation. It contains no readable text.
        from .text_receipts import LINES

        rgb = fingerprint(frame)
        for index, seal in LINES.items():
            if m.sha([rgb, index, quote]) == seal:
                return dict(proof, index=index, method="recorded", line=seal)
    elif native is True:
        for index, line in enumerate(_ocr(frame)):
            if re.search(r"(?<!\w)" + re.escape(quote) + r"(?!\w)", line):
                return dict(proof, index=index, method="ocr", line=digest(line.encode()))
    elif native is False:
        raster = Image.frombytes("RGB", m.VIEW, m.rgb(frame))
        target = m.line(quote).tobytes()
        for index in range(12):
            if raster.crop(m.rectangle(index)).tobytes() == target:
                return dict(proof, index=index, method="raster")
    raise Uncorroborated("unconfirmed quotation")


def evidence(edit, proof, pair, step):
    side, quote = edit["source"], edit["quote"]
    if side == "prior":
        require(proof is None and not quote and edit["basis"] == "genre prior", "invalid prior")
        return {"source": side, "step": step}
    frame = pair[int(side == "after")]
    require(
        type(proof) is dict
        and proof["source"] == side
        and proof["quote"] == quote
        and proof["image"] == digest(frame)
        and edit["basis"] != "genre prior",
        "wrong presentation",
    )
    if proof["method"] == "ocr":
        # The trusted journal head binds this original receipt. Never rerun an upgraded
        # OCR engine in a replay, or treat a text match as verified semantic truth.
        m.exact(proof, "method index source quote image line")
        require(quote and proof["index"] >= 0 and len(proof["line"]) == 64, "missing text receipt")
        if not _RESTORING.get():
            require(proof == attest(pair, edit, native=True), "changed text receipt")
    else:
        native = "recorded" if proof["method"] == "recorded" else False
        require(proof == attest(pair, edit, native=native), "changed witness")
    return dict(proof, step=step, before=digest(pair[0]), after=digest(pair[1]))


def revise(edit, prior, at, action, step):
    kind, grade, conflict = edit["basis"], edit["confidence"], edit["conflict"]
    claim, other = edit["proposition"], edit["competing"]
    quote = edit["quote"]
    terms = m.vocabulary(quote) | m.vocabulary(" ".join(action["keys"]))
    if prior:
        terms.update(m.vocabulary(prior["proposition"] + " " + prior["competing"]))
    if kind == "genre prior":
        require(not prior and edit["source"] == "prior" and other == "unknown", "specific prior")
        terms.clear()
    if kind == "statement":
        require(quote and claim == quote, "statement must be verbatim")
    if kind == "observation":
        require(edit["source"] == "after", "missing consequence")
    if kind != "statement":
        require(grade in m.BANDS[:2], "unsupported confidence")
    if conflict != "none":
        require(
            prior and at["step"] > prior["latest"]["step"] and grade in m.BANDS[:2],
            "unsupported contradiction",
        )
        if conflict == "failed prediction":
            require(
                prior["basis"] == "prediction"
                and edit["source"] == "after"
                and (
                    grade == "unknown" or m.BANDS.index(grade) < m.BANDS.index(prior["confidence"])
                ),
                "no earlier prediction or no weakening",
            )
    if any(m.vocabulary(text) - (terms | COMMON) for text in (claim, other)):
        raise Uncorroborated("unsupported terms")
    past = prior or {}
    revision = {
        "step": step,
        "basis": kind,
        "assertion": claim,
        "scope": edit["scope"],
        "confidence": grade,
        "competing": other,
        "conflict": conflict,
        "at": at,
    }
    supports = kind != "genre prior" and conflict == "none"
    return {
        "proposition": claim,
        "scope": edit["scope"],
        "basis": kind,
        "confidence": grade,
        "speculative": kind != "statement",
        "competing": other,
        "origin": past.get("origin", {"basis": kind, "step": step}),
        "first_support": past.get("first_support") or (at if supports else None),
        "last_support": at if supports else past.get("last_support"),
        "first": past.get("first", at),
        "latest": at,
        "last_use": step,
        "used_at": past.get("used_at"),
        "uses": past.get("uses", 0),
        "contradiction": conflict if conflict != "none" else past.get("contradiction"),
        "contrary": at if conflict != "none" else past.get("contrary"),
        "revisions": [*past.get("revisions", ()), revision][-4:],
        "terms": sorted(m.vocabulary(claim + " " + other) - COMMON),
    }


class State(m.State):
    """The inherited dataclass has the same empty fingerprint and bounds as protocol 1."""

    selection = None

    def fingerprint(self):
        plain = super().fingerprint()
        return plain if self.selection is None else m.sha([plain, asdict(self.selection)])

    def apply(self, packet, pair, n):
        refs = positions(self)
        touched = set()
        rows = packet["reply"]["edits"] if packet["reply"] is not None else ()
        for edit, proof in zip(rows, packet["proofs"], strict=True):
            slot, op = edit["slot"], edit["op"]
            require(slot <= len(refs) and slot not in touched, "unavailable recall slot")
            if slot:
                touched.add(slot)
                ref = refs[slot - 1]
            else:
                ref = self.next_belief
                self.next_belief += 1
            prior = self.beliefs.get(ref)
            if op in ("use", "forget"):
                require(prior and proof is None, "unavailable impression")
                if op == "use":
                    prior["last_use"] = prior["used_at"] = n
                    prior["uses"] += 1
                else:
                    del self.beliefs[ref]
                continue
            at = evidence(edit, proof, pair, n)
            self.beliefs[ref] = revise(edit, prior, at, packet["action"], n)
        while len(self.beliefs) > self.limits.active:
            m.trim(self.beliefs, self.limits.active)
        if type(self.limits) is retrieval.Config:
            self.selection = retrieval.freeze(self, n, packet, COMMON)


DEFAULT_LIMITS = m.Limits()


class Experience(m.Life):
    """Reuse the original intent/commit journal, replay, public history and life binding."""

    def __init__(self, origin, first, limits=DEFAULT_LIMITS):
        limits = retrieval.normalize(limits)
        extended = type(limits) is retrieval.Config
        super().__init__(origin, first, DEFAULT_LIMITS if extended else limits)
        self.header.update(schema="phase4-v2" if extended else "phase4-v1", limits=asdict(limits))
        self.state = State(limits)

    def stage(
        self, selected, confirmed, after, reply, *, native=False, omitted=None, arranged=False
    ):
        before = self.ready().current
        require(selected == confirmed, "unconfirmed input")
        pair = (before, after)
        req = contract.update(self.state, pair, confirmed)
        rows = contract.edits(reply, req.references)["edits"]
        proofs = [attest(pair, row, native=native) for row in rows]
        self.begin(
            selected,
            confirmed,
            after,
            {
                "action": deepcopy(confirmed),
                "request": req.fingerprint(),
                "reply": reply,
                "proofs": proofs,
                "omitted": omitted,
                **({"arranged": True} if arranged else {}),
                **self.mapping(),
            },
        )

    def mapping(self):
        return (
            {"slots": positions(self.state)} if type(self.state.limits) is retrieval.Config else {}
        )

    def begin(self, decision, delivered, new, edits):
        fields = "action request reply proofs omitted"
        mapping = self.mapping()
        if edits.get("arranged") is True:
            fields += " arranged"
        m.exact(edits, fields + (" slots" if mapping else ""))
        if edits["reply"] is None:
            require(
                edits.get("arranged") is True
                and edits["request"] is None
                and edits["omitted"] is None
                and edits["proofs"] == []
                and edits["action"] == delivered
                and m.sha(edits.get("slots")) == m.sha(mapping.get("slots")),
                "missing assigned update",
            )
            return super().begin(decision, delivered, new, edits)
        if (lost := edits["omitted"]) is not None:
            m.exact(lost, "digest reason")
            require(
                not edits["reply"]["edits"]
                and type(lost["digest"]) is str
                and len(lost["digest"]) == 64
                and lost["reason"] in ("unconfirmed quotation", "unsupported terms"),
                "ambiguous missing update",
            )
        req = contract.update(self.state, (self.ready().current, new), delivered)
        require(
            edits["action"] == delivered
            and m.sha(edits.get("slots")) == m.sha(mapping.get("slots"))
            and edits["request"] == req.fingerprint()
            and len(edits["proofs"])
            == len(contract.edits(edits["reply"], req.references)["edits"]),
            "foreign update",
        )
        super().begin(decision, delivered, new, edits)

    @classmethod
    def restore(cls, origin, archive, frames, head, *, finish_pending=False):
        # Only the original hash-chained journal may rely on recorded OCR receipts.
        marker = _RESTORING.set(True)
        try:
            if archive["header"]["schema"] == "phase4-v2":
                # The original restore constructs a fixed m.Limits. Only decode the
                # different header here. Replay the exact same begin/commit operations.
                m.exact(archive, "header events")
                h = archive["header"]
                require(h["first"] in frames, "missing initial presentation")
                result = cls(origin, frames[h["first"]], retrieval.Config(**h["limits"]))
                require(result.header == h, "wrong life or checkpoint")
                for row in archive["events"]:
                    if row["event"] == "intent":
                        require(row["after"] in frames, "missing presentation")
                        result.begin(
                            row["action"], row["action"], frames[row["after"]], row["updates"]
                        )
                    else:
                        result.commit()
                    require(m.sha(row) == result.head, "state replay differs")
                require(result.head == head and set(frames) == set(result.views), "changed life")
                if result.pending and finish_pending:
                    result.commit()
                return result
            return super().restore(origin, archive, frames, head, finish_pending=finish_pending)
        finally:
            _RESTORING.reset(marker)
