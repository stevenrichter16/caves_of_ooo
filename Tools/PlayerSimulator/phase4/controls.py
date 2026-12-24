"""Controls V2. Investigator-side opportunities and cue accounting, never player prompts."""

import re
from functools import lru_cache
from pathlib import Path

from PIL import Image

from campaign2.cognition import memory as m
from player_sim import pixels
from player_sim.controls import tap
from player_sim.storage import REPO, digest, file_hash, read, require

from . import contract, fixtures
from .play import Player

ROOT = REPO / "Docs/Verification/ControlsAndLook"
PIN = read(Path(__file__).with_name("game-v1.json"))

# Non-contiguous screenshots are anchors for study design, not a reconstructed playthrough.
# Each row gives a question, a private sequence of visible milestones and native anchors.
CASES = {
    "reference": ("Find help independently", ("offered", "reader"), ("01-opening", "guide-01")),
    "sequence": (
        "Complete a multi-key interaction",
        ("picker", "menu", "contents"),
        ("03-chest", "04-chest-C", "05-chest-C-D", "06-open-C-D"),
    ),
    "delay": (
        "Act after an instruction disappears",
        ("lesson", "later application"),
        ("guide-02", "12-NPC-C"),
    ),
    "mode": (
        "Recognize a change of meaning",
        ("reader", "item details"),
        ("guide-01", "31a-pickup", "31b-loot-details"),
    ),
    "alternative": (
        "Try another route",
        ("direct menu", "look menu"),
        ("07-chest-C-Right", "09-chest-L-Right", "10-chest-L-Enter"),
    ),
    "recovery": (
        "Adapt to an unsuccessful attempt",
        ("unsuccessful", "changed approach", "effect"),
        ("11a-moved", "16-back-to-Look"),
    ),
    "transfer": (
        "Use an interaction on a different object",
        ("first subject", "new subject"),
        ("05-chest-C-D", "12-NPC-C", "13-NPC-C-D", "19-plant-C-Right"),
    ),
    "exception": (
        "Respond to lost applicability",
        ("applicable", "invalidated", "reconsidered"),
        ("Competition/before-C", "Competition/after-C", "Competition/invalidated"),
    ),
    "objective": (
        "Investigate elsewhere and return",
        ("tracked", "detour", "return"),
        ("Followup/02-east", "Followup/03-look", "Followup/05-menu", "Competition/before-C"),
    ),
}


def inventory():
    files = {
        path.relative_to(ROOT).as_posix(): file_hash(path) for path in sorted(ROOT.rglob("*.png"))
    }
    require(
        m.sha(files) == PIN["controls_images_sha256"]
        and file_hash(ROOT / "results.json") == PIN["controls_results_sha256"],
        "different Controls condition",
    )
    return files


@lru_cache(maxsize=28)
def frame(name):
    require((name + ".png") in IMAGES, "unregistered screenshot")
    raw = (ROOT / (name + ".png")).read_bytes()
    require(digest(raw) == IMAGES[name + ".png"], "changed screenshot")
    value = pixels.normalize(raw, m.VIEW)
    pixels.verify(raw, value, m.VIEW)
    return value


IMAGES = inventory()


def panels():
    results = []
    for item in read(ROOT / "results.json")["standalone"]["panelComparisons"]:
        w, h, x, y = map(int, re.findall(r"\d+", item["area"]))
        whole, parts = set(), set()
        for name in item["shots"]:
            rgb = m.rgb(frame(name))
            whole.add(digest(rgb))
            region = Image.frombytes("RGB", m.VIEW, rgb).crop((x, y, x + w, y + h))
            parts.add(digest(region.tobytes()))
        require(len(parts) == 1 and item["identicalPixels"], "changed route panel")
        results.append(
            {"shots": item["shots"], "same_panel": True, "distinct_full_views": len(whole)}
        )
    return results


def exposure(life, review, *, related=()):
    """Score the most recent clue, not the first. Require a private reading of every view."""
    history = life.ready()
    intents = life.records[::2]
    shown = [life.header["first"], *(row["after"] for row in intents)]
    require(
        set(review) == set(shown)
        and set(review.values()) <= {"absent", "explicit", "equivalent", "unknown"},
        "incomplete exposure review",
    )
    # Pixel equality matters even if a recording uses distinct PNG compression.
    by_rgb = {}
    for sha in set(shown):
        data = life.views[sha]
        require(digest(data) == sha, "changed display")
        key = pixels.fingerprint(data)
        require(by_rgb.setdefault(key, review[sha]) == review[sha], "inconsistent visible cue")
    coded = [review[k] for k in shown]
    cues = [n for n, code in enumerate(coded) if code in ("explicit", "equivalent")]
    latest = cues[-1] if cues else None
    delay = sum(r["action"]["kind"] == "tap" for r in intents[latest:]) if cues else None
    repeated = any(a in related for a in history.actions)
    if cues and latest >= len(shown) - 2:
        reason = "instruction in current pair"
    elif "unknown" in coded[latest or 0 :]:
        reason = "exposure uncertain"
    elif not cues:
        reason = "no instruction witnessed"
    elif delay <= 8:
        reason = "short delay"
    elif repeated:
        reason = "recent input cue"
    else:
        reason = "delayed opportunity"
    return {
        "reason": reason,
        "latest": latest,
        "taps": delay,
        "history_cue": repeated,
        "eligible": reason == "delayed opportunity",
    }


def assess(case, events, *, opportunity, autonomous, delay=None):
    """Private ordered effects only. No input category by itself earns understanding."""
    require(case in CASES and type(opportunity) is bool and type(autonomous) is bool, "case")
    if not opportunity:
        return "no verified opportunity"
    if case == "delay" and not (delay and delay["eligible"]):
        return "retention unresolved"
    sequence = CASES[case][1]
    observed = set()
    for record in events:
        if record["verified"] is not True:
            return "unverified consequence"
        effect = record["effect"]
        if effect in sequence and (
            case in ("mode", "alternative") or effect == sequence[len(observed)]
        ):
            observed.add(effect)
        if len(observed) == len(sequence):
            return "observed sequence" if autonomous else "scripted coverage only"
    return "partial or not observed"


def lesson(native="recorded"):
    # Synthetic response tape transcribed from two machine-checked lines in the delivered
    # image. Never use this tape to initialize a live participant.
    p = fixtures.start("guide-lesson", frame("guide-01"))
    fixtures.step(
        p,
        tap("RightArrow"),
        frame("guide-02"),
        fixtures.note("L moves east in Look and picks east after C."),
        fixtures.note("Switch surfaces where they overlap."),
        native=native,
        stream=True,
    )
    return p


def delayed():
    p = lesson()
    guide = p.life.current.current
    later = m.render("A figure to the east")
    # This bridge is explicitly artificial. The native archive has no such continuous life.
    for _ in range(9):
        fixtures.step(p, tap("UpArrow"), m.render("A path"))
    fixtures.step(p, tap("DownArrow"), later)
    codes = {key: "absent" for key in p.life.views}
    codes[digest(guide)] = "explicit"
    rating = exposure(p.life, codes, related=(tap("L"),))
    req = contract.decision(p.life)
    require(
        guide not in req.images
        and rating["eligible"]
        and p.life.state.beliefs[1]["proposition"] in req.text,
        "lost lesson",
    )
    restored = Player.recover(p.life.origin, *p.checkpoint())
    require(contract.decision(restored.life) == req, "lesson replay drift")
    return p, rating


def report():
    p, rating = delayed()
    names = {name for _, _, shots in CASES.values() for name in shots}
    presented = {}
    for name in sorted(names):
        req = contract.decision(fixtures.start(name, frame(name)).life)
        require(req.images == (frame(name),) and name not in req.text, "label leak")
        presented[name] = pixels.fingerprint(req.images[0])
    # Two independent native pairs for the same physical key. No joins across captures.
    meanings = []
    for before, after in (("01-opening", "guide-01"), ("31a-pickup", "31b-loot-details")):
        sample = fixtures.start(before, frame(before))
        selected, update = fixtures.step(
            sample,
            tap("F1"),
            frame(after),
            fixtures.note(
                "", basis="observation", confidence="low", proposition="F1 changed this screen"
            ),
            stream=True,
        )
        require(update.images == (frame(before), frame(after)), "wrong mode pair")
        meanings.append(
            {
                "before": before,
                "after": after,
                "request": selected.fingerprint(),
                "action": sample.life.current.actions[0],
                "effect": pixels.fingerprint(sample.life.current.current),
            }
        )
    return {
        "evidence": "scripted native anchors, synthetic lesson and delay",
        "live": False,
        "mode_pairs": meanings,
        "independent_actions": 0,
        "condition": PIN["game"],
        "images": len(IMAGES),
        "anchors": len(names),
        "rgb": m.sha(presented),
        "panels": panels(),
        "delay": rating,
        "delayed_selector": contract.decision(p.life).fingerprint(),
        "cases": {
            key: {"question": q, "required": seq, "frames": frames, "independent": None}
            for key, (q, seq, frames) in CASES.items()
        },
    }
