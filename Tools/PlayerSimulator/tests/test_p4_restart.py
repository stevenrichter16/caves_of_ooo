"""Narrow v2 contract checks. Fresh images and offline fake streams only."""

import json
import time
import unittest
from contextlib import ExitStack
from types import SimpleNamespace
from unittest.mock import patch

from test_phase4_live import Bridge, Disk, Fake

from campaign2 import fixtures as f
from campaign2.cognition import memory as m
from p4_restart import (
    access,
    budget,
    carry,
    dispatch,
    engine,
    instrument,
    locks,
    operations,
    pilot,
    plan,
    play,
    registration,
    store,
)
from p4_restart.actor import Actor
from p4_restart.cognition import contract
from phase4 import fixtures, retrieval
from phase4 import plan as design
from phase4.live import budget as old_budget
from phase4.live import locks as old_locks
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, canonical, digest, read, rows
from subscription import network

try:
    from jsonschema import Draft202012Validator
except ImportError:
    Draft202012Validator = None


BAD = {"edits": [{"op": "use", "slot": i} for i in (1, 2, 3)]}
EMPTY = {"edits": []}


def note(text, slot=0):
    fields = fixtures.note(text, confidence="low")
    for k in ("op", "slot", "proposition"):
        del fields[k]
    return {
        "op": "revise" if slot else "learn",
        "slot": slot,
        ("change" if slot else "new"): fields,
    }


def ask(p, key="B", words=("Blue", "Green", "Red")):
    req = p.reserve()
    choice = p.choose(fixtures.recorded(req, tap(key)))
    p.confirm(before=req.images[-1], delivered=choice, after=m.render(*words), settled=True)
    return p.reserve_update()


def current(arm, count):
    p = Actor(design.FREE[arm], m.render("Start"))
    if count:
        ticket, req = ask(p)
        new = {"edits": [note(t) for t in ("Blue", "Green", "Red")[:count]]}
        p.receive(ticket, contract.decode(req, new))
        p.commit()
    return p


def runner(root, replies):
    st = Disk(root)
    st.binding.update(study=plan.STUDY)
    b = budget.Book(st, vault=f.Vault())
    f.start(b)
    return access.Runner(b, SimpleNamespace(store=st, check=lambda *a: None), Fake(b, replies))


class Contract(unittest.TestCase):
    @unittest.skipIf(Draft202012Validator is None, "run the documented offline JSON Schema check")
    def test_actual_serialized_response_grammar(self):
        for arm in (0, 1):
            for count in (0, 1, 2, 3):
                with self.subTest(arm=arm, shown=count):
                    p = current(arm, count)
                    ticket, req = ask(p)
                    role = next(
                        s
                        for s in play.slots(p.name)
                        if s.role == "update" and s.step == p.life.step + 1
                    )
                    sent, wire, packet = dispatch.encode(role, p.life.ready(), actor=p)
                    public = json.loads(wire)
                    actual = public["text"]["format"]["schema"]
                    self.assertEqual(actual, packet["request"]["response_format"])
                    self.assertEqual(sent, req)
                    self.assertEqual(p.turn["ticket"], ticket)
                    self.assertEqual(p.turn["slots"], retrieval.positions(p.life.state))
                    data = json.loads(public["input"][0]["content"][0]["text"].splitlines()[-1])
                    self.assertEqual(len(data["recollections"]), count)
                    self.assertEqual(set(data), {"input", "recollections"})
                    self.assertEqual(
                        [r["proposition"] for r in data["recollections"]],
                        [p.life.state.beliefs[i]["proposition"] for i in p.turn["slots"]],
                    )
                    Draft202012Validator.check_schema(actual)
                    validator = Draft202012Validator(actual)
                    valid = [EMPTY, {"edits": [note("Red"), note("Green"), note("Blue")]}]
                    invalid = [{"edits": [note("Blue")] * 4}]
                    if not count:
                        invalid.append(BAD)
                    for slot in range(5):
                        for op in ("learn", "revise", "use", "forget"):
                            row = (
                                note("Red")
                                if op == "learn"
                                else note("Red", 1)
                                if op == "revise"
                                else {"op": op}
                            )
                            row["slot"] = slot
                            ok = slot == 0 if op == "learn" else 1 <= slot <= count
                            (valid if ok else invalid).append({"edits": [row]})
                    for value in valid:
                        validator.validate(value)
                        self.assertEqual(dispatch.answer(req, value), value)
                    for value in invalid:
                        self.assertFalse(validator.is_valid(value), value)
                        with self.assertRaises((Refused, ValueError)):
                            dispatch.answer(req, value)

    @unittest.skipIf(Draft202012Validator is None, "run the documented offline JSON Schema check")
    def test_failed_prediction_only_for_the_shown_prediction(self):
        p = current(1, 1)
        ticket, req = ask(p)
        belief = note("Red")
        belief["new"].update(basis="prediction", proposition="Red")
        p.receive(ticket, contract.decode(req, {"edits": [belief]}))
        p.commit()
        ticket, req = ask(p, words=("Green",))
        self.assertEqual(len(req.predictions), 1)
        slot = req.predictions[0]
        check = Draft202012Validator(json.loads(contract.wire(req))["text"]["format"]["schema"])
        failed = dict(note("Green")["new"], confidence="unknown", conflict="failed prediction")
        for invalid in (
            {"op": "revise", "slot": 3 - slot, "failure": failed},
            {"op": "revise", "slot": slot, "change": failed},
            {"op": "revise", "slot": slot, "failure": dict(failed, source="before")},
        ):
            self.assertFalse(check.is_valid({"edits": [invalid]}))
            with self.assertRaises(Refused):
                dispatch.answer(req, {"edits": [invalid]})
        reply = {"edits": [{"op": "revise", "slot": slot, "failure": failed}]}
        check.validate(reply)
        ref = p.turn["slots"][slot - 1]
        p.receive(ticket, contract.decode(req, reply))
        p.commit()
        self.assertEqual(p.life.state.beliefs[ref]["contradiction"], "failed prediction")
        self.assertEqual(p.life.state.beliefs[ref]["confidence"], "unknown")

    def test_revise_forget_use_and_stale_tickets(self):
        for arm in (0, 1):
            p = current(arm, 3)
            ids = retrieval.positions(p.life.state)
            ticket, req = ask(p, words=("Gold",))
            edits = {
                "edits": [note("Gold", 1), {"op": "forget", "slot": 2}, {"op": "use", "slot": 3}]
            }
            answer = contract.decode(req, edits)
            with self.assertRaises(Refused):
                p.receive("foreign", answer)
            p.turn["slots"].reverse()
            with self.assertRaises(Refused):
                p.receive(ticket, answer)
            p.turn["slots"].reverse()
            p.receive(ticket, answer)
            p.commit()
            self.assertEqual(p.life.records[-2]["updates"]["slots"], ids)
            self.assertEqual(p.life.state.beliefs[ids[0]]["proposition"], "Gold")
            self.assertNotIn(ids[1], p.life.state.beliefs)
            self.assertEqual(p.life.state.beliefs[ids[2]]["uses"], 1)
            head = p.life.head
            ticket, req = ask(p)
            p.receive(ticket, contract.decode(req, EMPTY))
            p.commit()
            self.assertNotEqual(head, p.life.head)
            self.assertEqual(len(p.life.state.beliefs), 2)

    def test_invalid_duplicate_and_actual_state_guard(self):
        for arm in (0, 1):
            for count in (0, 1):
                p = current(arm, count)
                head = p.life.head
                ticket, req = ask(p)
                duplicate = {"edits": [{"op": "forget", "slot": 1}, {"op": "use", "slot": 1}]}
                for invalid in (
                    BAD,
                    duplicate,
                    {"edits": [{"op": "use", "slot": True}]},
                    {"edits": [{"op": "use", "slot": 0}]},
                ):
                    with self.assertRaises(Refused):
                        dispatch.answer(req, invalid)
                with self.assertRaises(Refused):
                    p.receive(ticket, BAD if count == 0 else duplicate)
                self.assertEqual(p.life.head, head)
                self.assertIsNone(p.life.pending)
                self.assertEqual(p.turn["status"], "blocked")

    def test_raw_response_and_receipt_replay(self):
        for update in (EMPTY, {"edits": [note("A paper fan opens")]}):
            with f.folders() as root:
                r = runner(root, [tap("Enter"), update])
                result = pilot.check(r.book, r)
                self.assertEqual(result["applied"], len(update["edits"]))
                self.assertEqual(result, pilot.check(r.book))
                receipt = root / "receipts" / (plan.SLOTS[1].id + ".json")
                entry = read(receipt)
                self.assertEqual(entry["result"]["update"], update)
                self.assertEqual(len(r.book.attempts), 2)
                entry["result"]["update"] = BAD
                atomic(receipt, entry, replace=True)
                with self.assertRaises(Refused):
                    pilot.check(r.book)

    def test_no_second_send_and_recorded_ocr_replay(self):
        for arm in (0, 1):
            with f.folders() as root:
                update = {"edits": [note("Blue paper")]}
                r = runner(
                    root,
                    [
                        tap("L"),
                        update,
                        tap("L"),
                        {"edits": [{"op": "use", "slot": 1}]},
                        {"kind": "stop", "keys": []},
                    ],
                )
                b = r.book
                f.commit(b)
                f.commit(b)
                if arm:
                    for s in play.slots(design.FREE[0]):
                        b.skip(s, "unavailable")
                job = operations.UNITS["life-free"][arm + 1]
                setup = {"marks": {"exposure": 3}, "available": True}
                match = {"matched": True}
                trace = Bridge()
                with patch("p4_restart.cognition.memory._ocr", return_value=("Blue paper",)):
                    result = play.live(r, root, job, trace, setup, match, time.monotonic() + 1000)
                self.assertEqual(trace.deliveries, [tap("L")] * 2)
                views = [e for e in rows(root / "player/events.jsonl") if e["event"] == "view"]
                self.assertEqual([e["slots"] for e in views], [[], [], [1], [1], [1]])
                self.assertTrue(all(e["slots"] == e["turn"]["slots"] for e in views))
                again = budget.Book(b.store, vault=b.vault)
                again.reconcile()
                with patch("p4_restart.cognition.memory._ocr", side_effect=AssertionError):
                    self.assertEqual(play.audit(again, root, job, Bridge(), setup, match), result)
                self.assertEqual(len(b.attempts), 7)
                self.assertEqual(len(trace.deliveries), 2)


class Approval(unittest.TestCase):
    def test_study_is_distinct_and_carry_is_not_a_launch(self):
        self.assertNotEqual(budget.WATERMARK, old_budget.WATERMARK)
        self.assertFalse(set(locks.ROOTS) & set(old_locks.ROOTS))
        self.assertEqual(engine._core.launcher.HOME, locks.HOME)
        self.assertIsNot(engine._core.mac, carry.previous._core.mac)
        self.assertEqual(engine._core.launcher.CFG, carry.previous._core.launcher.CFG)
        self.assertEqual(instrument.source(), carry.previous._core.instrument.source())
        self.assertEqual(sum(operations.count(k) for k in operations.UNITS), 9)
        self.assertEqual(plan.check(), design.report()["roster"])
        self.assertEqual([x.role for x in plan.SLOTS].count("action"), 165)
        engine._prior.admit("life-free", ["opening"], None, [])
        with self.assertRaises(Refused):
            engine._prior.admit("isolation", ["1-A"], None, [])
        with self.assertRaises(Refused):
            engine._prior.admit("life-free", [design.FREE[0]], None, [])

    def test_new_header_and_gate(self):
        with f.folders() as root, ExitStack() as stack:
            files = [
                stack.enter_context(locks.private(root / str(n), create=True)) for n in range(8)
            ]
            spec = registration.specification()
            account = store._registered.Selected("account-1", digest(b"test"))
            st = store.Study(
                root / "6",
                files,
                account,
                enrollment={
                    "credits": False,
                    "cap": "at-most-10",
                    "source": "owner",
                    "ceiling": 300,
                    "code": store.fingerprint(),
                    "specification": digest(canonical(spec)),
                    "settling": plan.SETTLING,
                },
            )
            b = budget.Book(st, vault=f.Vault())
            b.start()
            instrument.install(st.home, creating=True)
            atomic(st.home / "protocol.json", spec)
            archive = SimpleNamespace(journals={})
            st.journal("assignments").write(
                "qualified",
                archives=registration._entry.original.heads(archive, archive),
                plan=plan.report(),
            )
            registration.verify(st, archive, archive, live=False)
            registration.allow(st, b, "preflight-1")
            self.assertEqual(spec["dry"]["study"], st.binding["study"])
            for stage in plan.ORDER[1:]:
                with self.assertRaises(Refused):
                    registration.allow(st, b, stage)
            store.stop(st.home)
            with self.assertRaises(network.Halt):
                registration.allow(st, b, "preflight-1")
