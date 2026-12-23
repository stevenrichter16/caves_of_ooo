import time
from unittest import TestCase
from unittest.mock import patch

from campaign2 import (
    budget,
    capture,
    contract,
    operations,
    plan,
    play,
    scripts,
    stimuli,
    store,
)
from campaign2 import fixtures as f
from campaign2 import synthetic as sim
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, canonical, rows


class Static(TestCase):
    def test_controlled_two_by_two_and_neutral_question(self):
        cases, proof = sim.art()
        self.assertEqual(len(cases), 8)
        for setting, d in proof.items():
            self.assertGreater(d["motion"]["count"], 50)
            self.assertNotEqual(d["cue"]["mask"], d["motion"]["mask"])
            inputs = [v.public for k, v in cases.items() if k.startswith(setting)]
            self.assertEqual(len({p.current for p in inputs}), 1)
            self.assertEqual(len({p.previous for p in inputs}), 4)
            self.assertTrue(all(p.actions == inputs[0].actions for p in inputs))
            for slot in plan.SLOTS:
                if slot.origin.startswith(setting):
                    req = contract.request(slot, cases[slot.origin].public)
                    self.assertEqual(req.probe, slot.role == "change")
                    self.assertNotIn(slot.origin, req.text)
        with self.assertRaises(Refused):
            stimuli.regions("direction", (0, 0, 10, 10))
        self.assertFalse(
            stimuli.compose("direction", [998, 612, 1200, 661], *([sim.picture(True)] * 3))[0]
        )

    def test_native_withheld_unseen_names_and_occlusion(self):
        marks = dict(native=1, focus=2, menu=3, examine=4)
        frames = {
            n: sim.frame(n, ui=ui)
            for n, ui in enumerate(
                ("Normal", "LookMode", "WorldActionMenuOpen", "AnnouncementOpen"), 1
            )
        }
        e = frames[1].evidence
        e.update(
            services=[
                scripts.CROPS[0],
                "0",
                "visible|True",
                "flat|True",
                "owner|True",
                "foreground|fixture",
            ],
            screenX=553,
            screenY=513,
            gridX=33,
            gridY=11,
        )
        frames[2].evidence.update(focus="33,11")
        frames[3].evidence.update(target="id|CandyCarrotCrop", items=["x|Examine|examine"])
        frames[4].evidence["reader"] = True

        def cases():
            return stimuli.native_frames(1, dict(marks=marks), frames.get)

        found, meta = cases()
        self.assertEqual(len(found), 3)
        self.assertEqual(meta["position"], [553, 513])
        for origin, value in found.items():
            slot = next(s for s in plan.SLOTS if s.origin == origin)
            req = contract.request(slot, value.public, **value.context)
            self.assertNotIn("Candy", req.text)
            self.assertEqual(len(req.images), 1)
        frames[2].evidence.update(focus="32,11")
        self.assertEqual(len(cases()[0]), 2)
        frames[4].evidence["reader"] = False
        self.assertEqual(len(cases()[0]), 1)
        e["services"].pop()
        self.assertEqual(len(cases()[0]), 0)


class Controller(TestCase):
    def conduct(self, role, answers, *, trace=None, match=True):
        job = next(
            j for j in operations.UNITS["fork-conversation"] if j.name == "conversation-" + role
        )
        trace = trace or sim.Sequence()
        events, skips, inputs = [], [], []

        def decide(slot, public, context):
            req = contract.request(slot, public, **context)
            inputs.append((public, req, context))
            return (req, answers.pop(0)) if answers else None

        def emit(kind, **kw):
            events.append((kind, kw))

        result = play.conduct(
            job,
            trace,
            trace.setup(job),
            dict(matched=match, available=True),
            decide,
            emit,
            lambda slot, reason: skips.append(reason),
        )
        return result, events, skips, inputs

    def test_no_clamp_or_undeclared_look(self):
        value = dict(tap("D"), then=[tap("D"), tap("D")], intention="select next item")
        end, events, skips, inputs = self.conduct("sequence_declare", [value])
        self.assertEqual((end["attempted"], end["physical"], end["queued"]), (1, 3, 2))
        self.assertEqual([e[1]["offset"] for e in events if e[0] == "select"], [0, 1, 2])
        self.assertEqual(skips, ["sequence-used"] * 2)
        self.assertEqual(len(inputs), 1)
        end, events, skips, inputs = self.conduct("deliberate", [tap("D")] * 3)
        self.assertEqual(end["physical"], 3)
        self.assertEqual(len(inputs), 3)
        self.assertEqual(inputs[-1][0].actions, (tap("D"), tap("D")))

    def test_interruption_no_feedback_or_silent_drift(self):
        first = dict(tap("B"), then=[tap("H"), tap("P")], intention="CANARY_PHRASE")
        second = dict(tap("Z"), then=[], intention="")
        third = dict(tap("Q"), intention="")
        with patch("campaign2.attention.interruption", return_value=dict(interrupt=True)) as fn:
            end, events, skips, inputs = self.conduct("sequence_declare", [first, second, third])
            self.assertEqual(fn.call_count, 1)
            self.assertTrue(all(type(v) is bytes for v in fn.call_args.args))
        self.assertEqual([x[2]["available"] for x in inputs], [3, 2, 1])
        self.assertEqual(inputs[-1][0].actions, (tap("B"), tap("Z")))
        self.assertNotIn("CANARY_PHRASE", inputs[-1][1].text)
        self.assertEqual(end["interruptions"], 1)

    def test_legitimate_end_and_no_failed_key(self):
        for action, exit in (
            ([], "safety-stop"),
            ([dict(kind="pause", keys=[]), dict(kind="stop", keys=[])], "voluntary-stop"),
        ):
            end, events, skips, inputs = self.conduct("deliberate", action)
            self.assertEqual(end["end"], exit)
            self.assertEqual(end["physical"], 0)
        end, events, skips, inputs = self.conduct(
            "deliberate", [tap("C")], trace=sim.Sequence(death_at=3)
        )
        self.assertEqual(end["end"], "death")
        self.assertEqual(skips, ["death"] * 2)
        end, events, skips, inputs = self.conduct("deliberate", [], match=False)
        self.assertFalse(inputs)
        self.assertEqual(skips, ["unmatched"] * 3)

    def test_actual_bridge_controller_replay_failed_receipt_and_tamper(self):
        for fail in (False, True):
            with f.folders() as root, f.study(root) as st:
                b = budget.Book(st, vault=f.Vault())
                f.start(b)
                job = operations.UNITS["life-w1"][0]
                first, second, third = play.slots(job)[:3]
                f.commit(b)
                while b.next != first:
                    b.skip(b.next, "unavailable")
                cap = store.Capacity(st, volumes=[root], read_free=lambda _: 80 << 30)
                runner = sim.runner(b, cap)
                if fail:
                    runner.connection.account.failed.add(first.id)
                runner.connection.account.choices[second.id] = dict(kind="pause", keys=[])
                runner.connection.account.choices[third.id] = dict(kind="stop", keys=[])
                match = dict(matched=True, available=True)
                with sim.game(root, job.name) as channel:
                    run = channel.run
                    trace = capture.Trace(job, channel)
                    setup = capture.scripted(job, trace)
                    got = play.live(runner, run, job, trace, setup, match, time.monotonic() + 300)

                def replay():
                    other = capture.Playback(run).trace(job)
                    self.assertEqual(capture.scripted(job, other), setup)
                    self.assertEqual(play.audit(b, run, job, other, setup, match), got)
                    other.finish()

                replay()
                self.assertEqual(got["physical"], int(not fail))
                path = run / "player/events.jsonl"
                entries = rows(path)
                entries[0]["attention"]["boxes"] = [[1, 2, 3, 4]]
                atomic(path, b"".join(canonical(e) + b"\n" for e in entries), replace=True)
                with self.assertRaises(Refused):
                    replay()
