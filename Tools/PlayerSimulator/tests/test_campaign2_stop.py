"""Script-only stop review against disposable recordings."""

import unittest
from copy import deepcopy
from unittest.mock import patch

from campaign2 import capture, engine, operations, scripts
from campaign2 import fixtures as f
from campaign2 import synthetic as sim
from player_sim.checkpoints import identity
from player_sim.storage import Refused, atomic, canonical, digest, tree_hash
from Review import stop_audit as audit
from sixway import space


class Stopped(unittest.TestCase):
    def test_clock_order_and_gap(self):
        event = dict(before=dict(at=5.0), queued=5.1, down=8, up=8.2)
        stats = audit.partition(event, 4)
        self.assertAlmostEqual(stats["queue_to_confirmation"], 2.9)
        self.assertAlmostEqual(stats["last_sample_to_queue"], 0.1)
        for time in (3, 4.9, 8.5, float("nan")):
            with self.assertRaises(Refused):
                audit.partition(dict(event, queued=time), 4)

    def test_report_preserves_excess_but_checks_reserves(self):
        size = space.TARGET + 1
        free = {"device": 50 * space.GIB}
        row = dict(
            kind="built",
            data=dict(
                free=free,
                by_category=dict(builds=size),
                used=size,
                peak=size,
                minimum=free,
                margin=space.MARGIN,
                additional=0,
                persistent=0,
            ),
        )
        self.assertTrue(audit.metric([row])["last_exceeds_target"])
        for bad in (
            dict(peak=0),
            dict(margin=0),
            dict(by_category={}),
            dict(minimum={}),
            dict(additional=space.CAP),
            dict(persistent=size),
        ):
            with self.assertRaises(Refused):
                audit.metric([dict(row, data=dict(row["data"], **bad))])

    def test_incomplete_assignment_and_post_stop_tampering(self):
        with f.folders() as folder:
            job = operations.UNITS["test-b"][1]
            run = engine.mac.new_run(folder, job.name)
            app = dict(bundle="simulation")
            saved = dict(state=identity(sim.frame(2).receipt), sha256=digest(b"copy"))
            reg = scripts.registration(job)
            atomic(run / "registration.json", reg)
            start = dict(
                bundle=app["bundle"],
                restore=saved,
                registration=digest(canonical(reg)),
                started=1,
                until=1 + job.seconds,
            )
            with sim.game(folder, job.name, product=app) as channel:
                trace = capture.Trace(job, channel)
                state = capture.scripted(job, trace, saved)
                stamp = dict(setup=state, match=None)
                atomic(run / "handoff.json", stamp)
                hand = dict(
                    launch=channel.launch, batch=trace.index, digest=digest(canonical(stamp))
                )
            roster = {job.name: ("test-b", run)}
            with (
                patch.object(audit, "TAIL", tree_hash(run)),
                patch.object(
                    engine.build, "domain_paths", return_value=(folder / "domain", folder / "prefs")
                ),
            ):

                def check(note):
                    audit.tail(run, job, app, start, note, saved)

                check(hand)
                self.assertEqual(audit.inputs(roster)["taps"], 4)
                for key, value in (("batch", 99), ("launch", "other"), ("digest", "0" * 64)):
                    bad = deepcopy(hand)
                    bad[key] = value
                    with self.assertRaises(Refused):
                        check(bad)
                path = channel.directory / "before.2.png"
                original = path.read_bytes()
                atomic(path, b"changed", replace=True)
                with self.assertRaises(Refused):
                    check(hand)
                with self.assertRaises(Refused):
                    audit.inputs(roster)
                atomic(path, original, replace=True)
                check(hand)
                atomic(run / "record.json", {})
                with self.assertRaisesRegex(Refused, "missing exit"):
                    check(hand)


class PartialViewing(unittest.TestCase):
    def test_visible_controls_and_seal(self):
        from types import SimpleNamespace

        from Review import stop_pages as p

        with f.folders() as root:
            st = SimpleNamespace(home=root)
            job = operations.UNITS["test-b"][0]
            saved = dict(state=identity(sim.frame(2).receipt), sha256=digest(b"copy"))
            with sim.game(root, job.name) as channel:
                trace = capture.Trace(job, channel)
                capture.scripted(job, trace, saved)
            run = root / job.name
            deck = p.cards(st, {job.name: ("test-b", run)})
            (alias,) = deck
            self.assertNotIn(job.name, alias)
            self.assertEqual(len(deck[alias]), 5)
            self.assertEqual(deck[alias][1]["caption"], "No key")
            for card in deck[alias]:
                self.assertNotIn("detail", card)
                self.assertEqual([x[0] for x in card["images"]], ["Before", "After"])
            joined = p.steps(st, job.name, run, True)
            self.assertEqual(joined[0]["detail"]["batch"], 2)
            self.assertEqual(len(joined[0]["images"]), 5)
            self.assertEqual(len(joined[1]["images"]), 4)
            note = dict(
                access="informed builder",
                observations={alias: [dict(step=1, note="There is a view.")]},
            )
            self.assertEqual(p.reading(note, deck), note)
            for bad in (
                dict(note, access="blind"),
                dict(note, observations={}),
                dict(note, observations={alias: [dict(step=6, note="Impossible.")]}),
            ):
                with self.assertRaises(Refused):
                    p.reading(bad, deck)

    def test_size_and_no_overwrite(self):
        from types import SimpleNamespace

        from Review import stop_pages as p

        with f.folders() as root:
            out = root / "review"
            out.mkdir(mode=0o700)
            guard = SimpleNamespace(target=None)
            for name, data in (("unregistered", b"x"), (p.JOINED, b"y" * (p.LIMIT + 1))):
                with self.assertRaises(Refused):
                    p.save(out, {name: data}, guard)
            files = {p.VISIBLE: b"first"}
            p.save(out, files, guard)
            with self.assertRaises(Refused):
                p.save(out, files, guard)
            p.ensure(out, files)
            with self.assertRaises(Refused):
                p.ensure(out, {p.VISIBLE: b"other"})
            self.assertIsNone(guard.target)


class ScreenChecks(unittest.TestCase):
    def test_a_single_color_delta_still_breaks_exact_identity(self):
        from PIL import Image

        from campaign2 import attention
        from Review import stop_screen as s

        a = Image.new("RGB", attention.VIEW)
        b = a.copy()
        b.putpixel((1000, 750), (0, 1, 0))
        d = s.difference(attention.png(a), attention.png(b))
        self.assertEqual(
            (d["different"], d["over_eight"], d["bounds"]), (1, 0, (1000, 750, 1001, 751))
        )
        self.assertEqual(d["regions"]["log"], 1)
        self.assertEqual(d["regions"]["guide"], 0)

    def test_account_for_intersecting_boxes_once(self):
        from Review import stop_screen as s

        self.assertEqual(s.native([[2, 0, 7, 5], [5, 0, 10, 5]], (0, 0, 10, 5)), [40, 50])

    def test_false_negative_is_preserved_without_policy_override(self):
        from Review import stop_screen as s

        frames = {n: sim.frame(n, ["DownArrow"], ui="PickupOpen") for n in (2, 3, 4)}
        frames[3].evidence["cursor"] = 1
        script = s.Script({}, frames, {}, None)
        before = s.key_changes(script)
        self.assertEqual([v["group"] for v in before], ["selection", "selection"])
        frames[3].evidence["cursor"] = 0
        self.assertEqual([v["group"] for v in s.key_changes(script)], ["other", "other"])
        for a, b in zip(before, s.key_changes(script), strict=True):
            self.assertFalse(a["interrupt"] or b["interrupt"])
            self.assertEqual(a["dense"], b["dense"])
        self.assertEqual(s.preview(frames[2].view), s.preview(frames[4].view))
