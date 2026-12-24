"""Rendered fixture controls. No assumptions of successful native qualification."""

import unittest
from copy import deepcopy
from dataclasses import replace
from functools import lru_cache
from io import BytesIO
from unittest.mock import patch

from PIL import Image, ImageDraw
from test_p4_acquisition import actor, note, step

from campaign2.cognition import memory as m
from p4_acquisition import transfer as t
from player_sim.controls import tap
from player_sim.player import Request
from player_sim.storage import Refused, digest

TARGET = (t.ITEM, "stack1")
OTHER = ("Vial", "stack2")
SUBJECTS = ("recipient", "neighbor")
LATER = ("new", "other")


@lru_cache
def ledger(active):
    image = Image.new("RGB", m.VIEW)
    draw = ImageDraw.Draw(image)
    for n in range(7):
        x = 24 + 176 * n
        draw.rectangle(
            (x, 76, x + 167, 115),
            outline=(191, 186, 15) if n == active else (32, 103, 68),
        )
    f = BytesIO()
    image.save(f, "PNG")
    return f.getvalue()


def page(n=0, selected=TARGET, **kwargs):
    return t.Page(ledger(1), "InventoryOpen", "Inventory", n, selected, **kwargs)


EQUIPMENT = t.Page(ledger(0), "InventoryOpen", "Equipment")
ITEM = page(popup=TARGET, shortcut="H")


def script(*pages):
    calls = []

    def take(key):
        calls.append(key)
        return pages[len(calls) - 1]

    return calls, take


def label(image, subjects=(), surface="map", **kw):
    return t.Visible(
        digest(image),
        surface,
        subjects,
        kw.get("disclosed", False),
        kw.get("preview", False),
    )


def trial(exposure=True):
    prior = m.render("Dust")
    arranged = m.render("Two figures")
    aim = m.render("Target")
    effect = m.render("Both freeze" if exposure else "One freezes")
    road = m.render("An empty road")
    later = m.render(*LATER)
    route = t.menu(script(EQUIPMENT, page(), ITEM)[1], TARGET)
    hits = SUBJECTS if exposure else SUBJECTS[:1]
    throw = t.Throw(
        route,
        TARGET,
        3,
        2,
        40,
        55,
        ("RightArrow",) * 3,
        (*route.keys, *("RightArrow",) * 3, "Enter"),
        hits,
        hits,
        (label(aim, surface="targeting"), label(effect, hits, disclosed=exposure)),
        (23, 5),
        3,
    )
    travel = tuple(
        t.Walk("LeftArrow", 20 - i, 5, 55 + 10 * i, label(road), label(road))
        for i in range(1, 10)
    )
    case = t.Trial(
        (prior, arranged, arranged),
        label(arranged, SUBJECTS),
        (20, 5),
        m.sha("supplies"),
        SUBJECTS,
        LATER,
        throw,
        travel,
        m.sha("pack"),
        (label(road), label(later, LATER)),
        route,
    )
    return case, (aim, effect), Request("", (road, later))


def probes(learned):
    case, pair, req = learned
    p = actor()
    step(
        p,
        note("Shadows mark paths through the wood.", "inference"),
        after=m.render("A shaded trail"),
    )
    p.refresh(case.arrangement[2], at=p.life.at + 1)
    for key in case.event.inputs[:-1]:
        step(p, key=key, after=pair[0])
    step(
        p,
        note("A splash may reach both figures.", "inference"),
        key="Enter",
        after=pair[1],
    )
    outcome = p.life.step
    p.refresh(req.images[0], at=p.life.at + 1)
    for w in case.travel:
        step(p, key=w.key, after=req.images[0])
    for names in ((*LATER, "fruit"), LATER, ("fruit",)):
        life = deepcopy(p.life)
        seen = m.render(*names)
        life.refresh(seen, at=life.at + 2)
        yield t.Probe(
            life,
            2,
            1,
            outcome,
            1,
            m.sha("pack"),
            (label(life.current.previous), label(seen, names)),
            names,
        )


class Navigation(unittest.TestCase):
    def test_only_switch_if_needed(self):
        for initial in ([], [EQUIPMENT]):
            calls, take = script(*initial, page(0, OTHER), page(1), ITEM)
            route = t.menu(take, TARGET)
            self.assertEqual(
                calls, ["I"] + (["Tab"] if initial else []) + ["DownArrow", "Enter"]
            )
            self.assertEqual(route.keys, tuple(calls + ["H"]))

    def test_stop_on_stationary_cursor_or_identity_failure(self):
        for pages in (
            (page(0, OTHER), page(0, OTHER)),
            (page(), replace(ITEM, popup=OTHER)),
            (page(), replace(ITEM, selected=OTHER)),
            (EQUIPMENT, EQUIPMENT),
            (replace(page(), image=ledger(0)),),
            (page(selected=None),),
            (page(), replace(ITEM, shortcut="")),
            (replace(page(), image=ledger(2)),),
        ):
            calls, take = script(*pages)
            with self.assertRaises(Refused):
                t.menu(take, TARGET)
            self.assertEqual(len(calls), len(pages))


class Strategy(unittest.TestCase):
    def test_match_and_effect(self):
        learned, neutral = trial(), trial(False)
        self.assertTrue(t.opportunities(learned, neutral))
        self.assertEqual(
            t.measure(tap("I")),
            {
                "inventory_entry": True,
                "selected": None,
                "thrown": None,
                "consequence": None,
            },
        )
        self.assertFalse(t.measure(tap("L"))["inventory_entry"])
        case, pair, req = learned
        event = case.event
        for error in (
            {"actual": OTHER},
            {"reach": 2},
            {"focus": (23, 6)},
            {"after": 3},
            {"end": 40},
            {"visible": SUBJECTS[:1]},
            {"affected": ("another", "neighbor")},
            {"inputs": event.inputs[:-1]},
            {
                "outcome_pair": (
                    replace(event.outcome_pair[0], preview=True),
                    event.outcome_pair[1],
                )
            },
            {
                "aim": ("LeftArrow",) * 13,
                "inputs": (*event.route.keys, *("LeftArrow",) * 13, "Enter"),
            },
        ):
            with self.assertRaises(Refused):
                t.opportunities(
                    (replace(case, event=replace(event, **error)), pair, req), neutral
                )

    def test_missing_render_travel_and_disclosure(self):
        case, pair, req = trial()
        a, b = case.offer
        neutral = trial(False)
        first = case.travel[0]
        for error in (
            {"arrangement": (case.arrangement[1],) * 3},
            {"travel": case.travel[:-1]},
            {"travel": (replace(first, x=13), *case.travel[1:])},
            {
                "travel": (
                    replace(first, after=replace(first.after, disclosed=True)),
                    *case.travel[1:],
                )
            },
            {"offer": (a, replace(b, surface="popup"))},
            {"offer": (a, replace(b, subjects=LATER[:1]))},
            {"resources": m.sha("other")},
            {"supplies": m.sha("other")},
            {"later_route": t.Route(TARGET, ("I", *("DownArrow",) * 10, "Enter", "H"))},
        ):
            with self.assertRaises(Refused):
                t.opportunities((replace(case, **error), pair, req), neutral)
        with self.assertRaises(Refused):
            t.opportunities((case, pair[::-1], req), neutral)

    def test_arrangement_must_precede_witnessed_inventory_entry(self):
        learned, neutral = trial(), trial(False)
        items = list(probes(learned))
        case, pair, req = learned
        anchor = items[1]
        first = anchor.life.records[::2][anchor.outcome_step - len(case.event.inputs)]
        self.assertEqual(first["action"], tap("I"))
        self.assertEqual(first["before"], case.rendered.image)

        other = m.render("Two figures on a different road")
        swapped = replace(
            case,
            arrangement=(case.arrangement[0], other, other),
            rendered=label(other, case.subjects),
        )
        alternate = swapped, pair, req
        # The replacement is internally consistent but belongs to a different history.
        self.assertTrue(t.opportunities(alternate, neutral))
        with patch.object(t.comparison, "freeze", return_value=[]) as freeze:
            with self.assertRaises(Refused):
                t.freeze(items, alternate, neutral)
            freeze.assert_not_called()

    def test_frozen_map_choice_before_preview(self):
        learned, neutral = trial(), trial(False)
        items = list(probes(learned))
        schedule = t.freeze(items, learned, neutral)
        self.assertEqual(len(schedule), 36)
        for meta, req in schedule:
            views = items[meta["origin"]].reviews
            self.assertEqual(req.record()["views"], [v.image for v in views])
            self.assertEqual(meta["target"], "I")
            self.assertNotIn("stack1", req.text)
        a, b = items[0].reviews
        with self.assertRaises(Refused):
            t.freeze(
                [*items[:2], replace(items[2], subjects=("another",))], learned, neutral
            )
        case, pair, req = learned
        mismatch = replace(case.travel[0], before=label(m.render("Another route")))
        with self.assertRaises(Refused):
            t.freeze(
                items,
                (replace(case, travel=(mismatch, *case.travel[1:])), pair, req),
                neutral,
            )
        for error in (
            {"reviews": (replace(a, preview=True), b)},
            {"reviews": (replace(a, surface="inventory"), b)},
            {"reviews": (b, a)},
            {"reviews": (a, replace(b, disclosed=True))},
            {"reviews": (a, replace(b, subjects=()))},
            {"target": 1},
            {"outcome_step": 3},
            {"resources": m.sha("other")},
        ):
            with self.assertRaises(Refused):
                t.freeze([replace(items[0], **error), *items[1:]], learned, neutral)
        scene = deepcopy(items[0])
        scene.life.current = replace(scene.life.current, current=ledger(1))
        with self.assertRaises(Refused):
            t.visible(
                (scene.life.current.previous, ledger(1)),
                (a, replace(b, image=digest(ledger(1)))),
                scene.subjects,
            )


if __name__ == "__main__":
    unittest.main()
