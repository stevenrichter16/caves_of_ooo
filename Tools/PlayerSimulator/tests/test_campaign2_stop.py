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
