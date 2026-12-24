"""Focused release tests at the bridge, projection, launch and reporting boundaries."""

import json
import time
import unittest
from contextlib import ExitStack
from types import SimpleNamespace
from unittest.mock import patch

from test_phase4_live import Bridge, fake

from campaign2 import fixtures as f
from campaign2 import synthetic
from phase4 import comparison
from phase4 import plan as proposal
from phase4.live import (
    access,
    budget,
    capture,
    dispatch,
    engine,
    instrument,
    locks,
    operations,
    plan,
    play,
    registration,
    reports,
    scripts,
    store,
    transfer,
)
from player_sim import build, build_review
from player_sim.controls import tap
from player_sim.storage import (
    REPO,
    Refused,
    atomic,
    canonical,
    digest,
    file_hash,
    new_dir,
    read,
    tree_hash,
)
from subscription import network


class Release(unittest.TestCase):
    def test_enrollment_and_stage_order(self):
        with f.folders() as root, ExitStack() as stack:
            files = [
                stack.enter_context(locks.private(root / name, create=True))
                for name in (
                    "one",
                    "two",
                    "three",
                    "four",
                    "profile",
                    "budget",
                    "active",
                    "assignment",
                )
            ]
            account = store.Selected("account-1", digest(b"test"))
            spec = registration.specification()
            enrollment = {
                "ceiling": 300,
                "credits": False,
                "cap": "at-most-10",
                "source": "owner",
                "settling": plan.SETTLING,
                "code": store.fingerprint(),
                "specification": digest(canonical(spec)),
            }
            st = store.Study(root / "active", files, account, enrollment=enrollment)
            book = budget.Book(st, vault=f.Vault())
            book.start()
            instrument.install(st.home, creating=True)
            atomic(st.home / "protocol.json", spec)
            prior = SimpleNamespace(journals={})
            st.journal("assignments").write(
                "qualified",
                archives=registration.original.heads(prior, prior),
                plan=proposal.report(),
            )
            registration.verify(st, prior, prior, live=False)
            registration.allow(st, book, "preflight-1")
            for stage in plan.ORDER[1:]:
                with self.assertRaises(Refused):
                    registration.allow(st, book, stage)
            store.stop(st.home)
            with self.assertRaises(network.Halt):
                registration.allow(st, book, "preflight-1")
            reread = store.Study(st.home, files, account)
            self.assertEqual(budget.Book(reread, vault=book.vault).reconcile(), book.watermark())

    def test_new_game_only(self):
        self.assertEqual(build_review.scripts(REPO)[1], plan.SCRIPTS)
        self.assertNotEqual(build.ROOT, locks.HOME)
        self.assertEqual(engine._core.build.ROOT, locks.HOME)
        self.assertEqual(engine._core.launcher.CFG["game"], plan.GAME)
        self.assertEqual(engine._core.build_review.SCRIPTS, {plan.GAME: plan.SCRIPTS})
        builds = read(REPO / "Assets/Resources/Content/Data/Builds/StartingBuilds.json")["Builds"]
        self.assertEqual(builds[6]["Id"], "classic")
        self.assertIn(b"Stale choice withheld", instrument.source())
        a = instrument._prior._builder
        self.assertEqual(a.PLAN["game"], plan.GAME)
        self.assertTrue(a.SCRIPTS[plan.GAME] == plan.SCRIPTS)
        engine._prior.admit("isolation", ["1-A"], None, [])
        with self.assertRaises(Refused):
            engine._prior.admit("life-free", ["opening"], None, [])

    def test_opening_inputs_and_persistence(self):
        frames = []

        def take(action, op, arg, sync):
            keys = action["keys"] if action else []
            key = keys[-1] if keys else ""
            ui = {"C": "AwaitingTalkDirection", "L": "LookMode", "Q": "QuestLogOpen"}.get(
                key, "Normal"
            )
            frame = synthetic.frame(len(frames) + 2, keys, ui=ui, op=op)
            frame.receipt["build"] = "classic"
            frame.evidence["reader"] = key == "F1"
            frames.append(frame)
            return frame

        record = scripts.script(operations.UNITS["life-free"][0], take)
        self.assertTrue(record["available"])
        self.assertEqual(record["controls"][0]["action"], tap("Digit7"))
        self.assertEqual(frames[-2].receipt["keys"], ["F5"])
        self.assertEqual(record, json.loads(canonical(record)))

    def test_playback_track_a(self):
        with f.folders() as root:
            job = operations.UNITS["life-free"][2]
            r = fake(
                root,
                [
                    tap("F1"),
                    {"edits": []},
                    {"kind": "pause", "keys": []},
                    {"edits": []},
                    {"kind": "stop", "keys": []},
                ],
            )
            book = r.book
            st = r.store
            new_dir(st.home / "records")
            f.commit(book)
            f.commit(book)
            while book.next.origin != job.name:
                book.skip(book.next, "unavailable")
            events = st.journal("assignments")
            for i, (kind, data) in enumerate(
                [
                    ("qualified", {"plan": proposal.report()}),
                    ("launch", {"run": job.name, "unit": "life-free"}),
                ]
            ):
                events.write(kind, **data)
                events.items[-1]["index"] = i

            original = synthetic.frame

            def frame(*args, **kw):
                kw["ui"] = "Normal"
                return original(*args, **kw)

            with patch.object(synthetic, "frame", frame), synthetic.game(root, job.name) as channel:
                run = root / job.name
                trace = capture.Trace(job, channel)
                setup = capture.scripted(job, trace)
                match = engine.compare(st, job, setup)
                played = play.live(r, run, job, trace, setup, match, time.monotonic() + 1000)
            atomic(run / "record.json", {"played": played})
            with self.assertRaises(Refused):
                reports.preliminary(book, run)
            events.write(
                "exit",
                run=job.name,
                unit="life-free",
                seal={"record": file_hash(run / "record.json"), "run": tree_hash(run)},
            )
            events.items[-1]["index"] = 2
            recorded = capture.Playback(run).trace(job)
            self.assertEqual(capture.scripted(job, recorded), setup)
            self.assertEqual(play.audit(book, run, job, recorded, setup, match), played)
            recorded.finish()
            summary = reports.preliminary(book, run)
            self.assertEqual([c["caption"] for c in summary["cards"]], ["F1", "pause", "stop"])
            reports.release(book, run)
            for word in ("update", "p4-roam", "arm", "recollections", "slot", "exposure"):
                self.assertNotIn(word, canonical(summary).decode())

    def test_rejected_selector_skips_one_update_only(self):
        with f.folders() as root:
            r = fake(root, [budget.REJECTION, {"kind": "stop", "keys": []}])
            b = r.book
            f.commit(b)
            f.commit(b)
            job = operations.UNITS["life-free"][1]
            setup = {"marks": {"exposure": 3}, "available": True}
            tr = Bridge()
            clock = f.FakeTime()
            # Simulate the full cooldown on both clocks without sleeping.
            clock.value = 0
            now = b.clock
            b.clock = budget.Clock(
                lambda: now.wall() + clock.value, lambda: now.ticks() + clock.value
            )
            with (
                patch.object(access.time, "sleep", lambda n: setattr(clock, "value", n)),
                patch.object(r.connection, "discover", return_value=plan.PLAN["model"]),
            ):
                out = play.live(r, root, job, tr, setup, {"matched": True}, time.monotonic() + 300)
            self.assertEqual(len(tr.deliveries), 0)
            self.assertEqual(b.skips[plan.SLOTS[3].id], "unavailable")
            self.assertEqual(out["interruptions"], 1)
            self.assertEqual(out, play.audit(b, root, job, Bridge(), setup, {"matched": True}))
            self.assertEqual(b.summary()["unknown"], 1)

    def test_prefix_nine_inputs_and_no_invented_updates(self):
        with f.folders() as root:
            r = fake(root, [{"edits": []}] * 3 + [{"kind": "stop", "keys": []}])
            b = r.book
            f.commit(b)
            job = operations.UNITS["transfer"][2]
            while b.next.origin != job.name:
                b.skip(b.next, "unavailable")

            def trace():
                tr = Bridge()
                for key in ("Q", "I", "Enter", *(["LeftArrow"] * 9)):
                    tr.take(tap(key))
                tr.frame_made([], "Another place")
                return tr

            tr = trace()
            controls = [
                {
                    "batch": n,
                    "action": tap(*frame.receipt["keys"]) if frame.receipt.get("keys") else None,
                }
                for n, frame in tr.frames.items()
            ]
            setup = {
                "available": True,
                "marks": {"earlier": 3, "exposure": tr.index},
                "controls": controls,
                "proof": {"learning": [4, 5, 6]},
            }
            out = play.live(r, root, job, tr, setup, {"matched": True}, time.monotonic() + 1000)
            self.assertEqual(out["delivered"], 0)
            self.assertEqual(len(b.attempts), 5)

            def inspect(p):
                self.assertEqual(p.life.step, 12)
                self.assertEqual(p.life.ready().actions, (tap("LeftArrow"),) * 8)
                self.assertIsNone(transfer.candidates(p, setup))

            again = play.audit(b, root, job, trace(), setup, {"matched": True}, freeze=inspect)
            self.assertEqual(out, again)
            self.assertEqual(b.next.origin, proposal.PAIR[1])

    def test_control_decode_and_mask(self):
        examples = list(comparison.examples(same_input=True))
        samples = comparison.freeze(examples)
        s = plan.SLOTS[264]
        meta, req = samples[0]
        public = examples[meta["origin"]].life.ready()
        self.assertEqual(dispatch.encode(s, public, fixed=samples[0])[0], req)
        with self.assertRaises(Refused):
            dispatch.encode(s, public, fixed=samples[1])
        with self.assertRaises(Refused):
            dispatch.encode(s, public, fixed=None)
