import time
import unittest
from unittest.mock import patch

from campaign2 import (
    budget,
    capture,
    contract,
    operations,
    play,
    recount,
    store,
    viewer,
)
from campaign2 import fixtures as f
from campaign2 import synthetic as sim
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, read


class Evidence(unittest.TestCase):
    def test_stale_target_and_sample_clocks(self):
        initial = dict(
            options=["first", "second"],
            cursor=0,
            revealing=True,
            offset=0,
            visible=2,
            offer=False,
            review=False,
            escape=True,
            page=0,
            pages=1,
        )
        self.assertEqual(recount.binding("Enter", initial), ("finish", "first"))
        self.assertEqual(
            recount.binding("Space", dict(initial, revealing=False, cursor=1)), ("select", "second")
        )
        self.assertIsNone(recount.binding("B", dict(initial, revealing=False, visible=1)))
        self.assertEqual(
            recount.spread([1, 4, 5, 6, 3, 8, 2, 7, 9, 10]), dict(n=10, median=5.5, p90=9)
        )
        self.assertIsNone(recount.spread([])["median"])
        with self.assertRaises(Refused):
            recount.spread([-1])

    def test_independent_usage_recount_and_missing(self):
        with f.folders() as root, f.study(root) as st:
            b = budget.Book(st, vault=f.Vault())
            f.start(b)
            cap = store.Capacity(st, volumes=[root], read_free=lambda _: 80 << 30)
            runner = sim.runner(b, cap)
            runner.decide(b.next, contract.pilot())
            data, results = recount.calls(st)
            self.assertEqual(data["known_tokens"], 3080)
            self.assertEqual(data["roles"]["pilot"]["attempted"], 1)
            b.reserve(b.next, b"example", {})
            report, _ = recount.calls(st)
            self.assertEqual((report["outstanding"], report["unknown"]), (1, 1))
            p = next((st.home / "receipts").iterdir())
            changed = read(p)
            changed["result"]["usage"]["total_tokens"] = 20
            atomic(p, changed, replace=True)
            with self.assertRaises(Refused):
                recount.calls(st)

    def test_player_recount_separate_channels_and_pages(self):
        with f.folders() as root, f.study(root) as st:
            b = budget.Book(st, vault=f.Vault())
            f.start(b)
            cap = store.Capacity(st, volumes=[root], read_free=lambda _: 80 << 30)
            runner = sim.runner(b, cap)
            job = operations.UNITS["life-w1"][1]
            # Prime synthetic slot accounting. Only this arm has player events.
            runner.decide(b.next, contract.pilot())
            while b.next != play.slots(job)[0]:
                b.skip(b.next, "unavailable")
            first, second, third = play.slots(job)[:3]
            runner.connection.account.choices.update(
                {
                    first.id: tap("X"),
                    second.id: dict(kind="pause", keys=[]),
                    third.id: dict(kind="stop", keys=[]),
                }
            )
            with sim.game(st.home, job.name) as c:
                t = capture.Trace(job, c)
                setup = capture.scripted(job, t)
                got = play.live(
                    runner, c.run, job, t, setup, dict(matched=True), time.monotonic() + 500
                )
            data, results = recount.calls(st)
            measured = recount.native_run(c.run, results)
            self.assertEqual(measured["calls"], [first.id, second.id, third.id])
            self.assertEqual(measured["intervals"]["capture_to_key"], dict(n=1, median=1, p90=1))
            self.assertEqual(measured["intervals"]["pre_key_gap"]["median"], 0.25)
            self.assertEqual(measured["intervals"]["settlement"]["n"], 2)
            self.assertEqual(measured["intervals"]["total_decision"]["n"], 3)
            self.assertEqual(
                (measured["physical"], measured["pauses"], measured["stops"]), (1, 1, 1)
            )
            self.assertEqual(got["end"], "voluntary-stop")
            tag = viewer.alias(job.name)
            atomic(c.run / "record.json", dict(played=got))
            with patch.object(viewer, "launch_index", return_value={job.name: c.run}):
                blind = viewer.display(b)
                self.assertEqual(viewer.display(b), blind)
                self.assertNotIn(job.name.encode(), blind)
                self.assertNotIn(b"investigator/", blind)
                private = viewer.actor_frames(b, True)[job.name]
                self.assertEqual(len(private[0]["images"]), 4)
                self.assertEqual(len(private[1]["images"]), 4)
                self.assertEqual(private[1]["images"][0][1], private[0]["images"][0][1])
                self.assertIn("before.", private[0]["images"][-2][1])
                self.assertEqual(private[-1]["caption"], "stop")
                note = dict(
                    access="informed builder",
                    answers={},
                    observations={tag: [dict(step=3, note="Player stopped.")]},
                )
                self.assertEqual(viewer.validate_notes(b, note), note)
                with self.assertRaises(Refused):
                    viewer.validate_notes(b, dict(note, access="blind"))
                note["observations"][tag][0]["step"] = 4
                with self.assertRaises(Refused):
                    viewer.validate_notes(b, note)
            p = c.directory / "input.5"
            event = read(p)
            atomic(p, dict(event, keys=["A"]), replace=True)
            with self.assertRaises(Refused):
                recount.native_run(c.run, results)

    def test_answers_cannot_be_executable(self):
        data = viewer.bundle(
            {"R1": [dict(caption="</script><script>alert(1)</script>", images=[])]}, "Fixture"
        )
        self.assertNotIn(b"<script>alert", data)
        self.assertEqual(data.count(b"</script>"), 2)
