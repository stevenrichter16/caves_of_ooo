"""Private mechanical controls and an independent cue × motion calibration."""

from dataclasses import asdict, replace
from io import BytesIO
from itertools import product

from PIL import Image, ImageDraw

from campaign2.cognition import memory as m
from campaign2.cognition import selector
from campaign2.cognition.cases import Bed
from player_sim.controls import tap
from player_sim.storage import digest, require

from . import contract
from .fixtures import note, recorded, start, step


def mechanics():
    # Investigator fixture only. The original preparation/roof/age gates still apply.
    plots = {
        "prepared": Bed(),
        "unprepared plantable grass": Bed(prepared=False),
        "roof": Bed(covered=True),
        "crowded": Bed(count=2),
        "mature": Bed(age=2),
        "already wetter": Bed(moisture=20),
        "empty": Bed(count=0),
    }
    watered = {name: bed.natural(11) for name, bed in plots.items()}
    wet = watered["prepared"]
    # One dry young replacement on the same physical bed. Reload preserves the window.
    replaced = replace(wet, moisture=0)
    saved = Bed(**asdict(replaced))
    require(
        wet.moisture == 10
        and all(watered[k] == plots[k] for k in plots if k != "prepared")
        and saved.natural(11) == replaced.natural(11) == replaced
        and saved.natural(12).moisture == 10,
        "natural rain controls",
    )
    cast, spent = wet.conjure(3)
    require(
        spent
        and cast.moisture == 40
        and cast.conjure(3) == (cast, True)
        and wet.conjure(4) == (wet, True)
        and plots["empty"].conjure(0) == (plots["empty"], True),
        "spell controls",
    )
    # The single-crop helper cannot represent two occupants. Use the separate core check
    # for that exception. Keep crop moisture, regional duration and cooldown distinct.
    return {
        "fixture_natural_moisture": {k: v.moisture for k, v in watered.items()},
        "replant_after_reload": [saved.natural(n).moisture for n in (11, 12)],
        "growth_after_dose": {"immediate": 0, "one_growth_unit_later": 1},
        "regional_window_world_ticks": 600,
        "world_ticks_per_growth_unit": 10,
        "cast": {
            "after_shower": cast.moisture,
            "after_refresh": cast.conjure(3)[0].moisture,
            "empty_cooldown": 5,
            "forced_indoor_pair": [40, 0],
        },
    }


def scene(text, offset):
    """A toy raster with an independently varying band of blue streaks."""
    image = Image.frombytes("RGB", m.VIEW, m.rgb(m.render(text)))
    draw = ImageDraw.Draw(image)
    for x in range(40, 1240, 40):
        for y in range(198, 740, 39):
            draw.line((x, y + offset, x - 3, y + 9 + offset), fill=(112, 160, 201), width=2)
    stream = BytesIO()
    image.save(stream, format="PNG", compress_level=3)
    return stream.getvalue()


def trial(dry, motion):
    p = start([dry, motion], m.render("A field"))
    early = "Rain. Wet soil"
    step(
        p,
        tap("Enter"),
        scene(early, 0),
        note(
            early,
            basis="prediction",
            scope="generally",
            confidence="low",
            proposition="All soil is wet after rain",
            competing="Only this soil is wet",
        ),
    )
    label = "Covered soil is dry" if dry else "Covered soil is wet"
    after = scene(label, 13 if motion else 0)
    # Artificial responses to labels, not an inference from the weather simulation.
    edits = []
    if dry:
        edits.append(
            note(
                label,
                op="revise",
                slot=1,
                basis="inference",
                scope="similar cases",
                confidence="unknown",
                conflict="failed prediction",
                proposition="Rain may not reach covered soil",
                competing="Only this soil is dry",
            )
        )
    _, update = step(p, tap("Enter"), after, *edits)
    req = contract.decision(p.life)
    action = selector.select(req, recorded(req, {"kind": "pause", "keys": []}))
    rgb = m.rgb(after)
    divider = 1280 * 150 * 3
    return {
        "dry": dry,
        "motion": motion,
        "reading": digest(rgb[:divider]),
        "weather": digest(rgb[divider:]),
        "views": update.record()["views"],
        "update": update.fingerprint(),
        "selector": req.fingerprint(),
        "belief": contract.recall(p.life.state)["recollections"][0],
        "selected": action,
        "considered_spell": None,
    }


def empty_cast():
    p = start("empty", m.render("A field"))
    step(p, tap("Enter"), m.render("Conjured rain"), note("Conjured rain"))
    step(
        p,
        tap("Enter"),
        m.render("No crops nearby", "Not ready"),
        note(
            "No crops nearby",
            op="revise",
            slot=1,
            basis="inference",
            confidence="low",
            proposition="Conjured rain might need nearby crops",
            competing="It might be too early",
        ),
    )
    return contract.recall(p.life.state)["recollections"][0]


def report():
    rows = [trial(dry, motion) for dry, motion in product((False, True), repeat=2)]
    require(
        len({r["update"] for r in rows}) == 4
        and len({r["reading"] for r in rows}) == 2
        and len({r["weather"] for r in rows}) == 2,
        "overlapping motion and evidence",
    )
    for a, b in (rows[:2], rows[2:]):
        require(
            a["reading"] == b["reading"]
            and a["weather"] != b["weather"]
            and a["belief"] == b["belief"],
            "motion assigned a rule",
        )
    return {
        "controls": mechanics(),
        "responses": rows,
        "empty_cast": empty_cast(),
        "synthetic": True,
        "autonomous_casts": 0,
        "live_understanding": None,
    }
