"""Wire, stream, receipts and v4 actor. All inputs and completions are artificial."""

import json
import time
import unittest
from contextlib import contextmanager
from copy import deepcopy
from types import SimpleNamespace
from unittest.mock import patch

from test_p4_acquisition import note, use
from test_p4_stage_b import MATCH, SETUP, STOP, Trace
from test_phase4_live import Disk

from campaign2 import fixtures as f
from campaign2.cognition import memory as m
from p4_acquisition import contract as previous
from p4_acquisition import evidence
from p4_stage_b import plan as enrolled
from p4_stage_b_v2 import budget, contract, dispatch, operations, pilot, plan, play
from p4_stage_b_v2.actor import Acquisition, Actor
from phase4 import fixtures
from player_sim.controls import tap
from player_sim.storage import Refused, atomic, canonical, digest, new_dir, read, rows
from subscription import network, stream

try:
    from jsonschema import Draft202012Validator
except ImportError:
    Draft202012Validator = None


def batch(*edits):
    return {"edits": list(edits)}


def cells(one=None, two=None, three=None):
    return {"edits": {"edit1": one, "edit2": two, "edit3": three}}


def change(i):
    return note(
        "Only the small lamp glowed.", "inference", slot=i, conflict="exception"
    )


LEARN = note("A lamp glowed.")
IDEA = note("Perhaps both lights will go out.", "prediction")
FAILED = note(
    "One light stayed on.",
    "observation",
    slot=1,
    conflict="failed prediction",
    grade="unknown",
)
SECRET = "omitted synthetic content"


def body(value):
    return fixtures.completed(
        value, usage={"input_tokens": 90, "output_tokens": 10, "total_tokens": 100}
    )


def opaque(text):
    """Synthetic extra fields must never escape the provider reader."""
    return fixtures.completed(
        None,
        usage={"input_tokens": 90, "output_tokens": 10, "total_tokens": 100},
        output=[
            {"type": "reasoning", "summary": [{"text": SECRET}]},
            {
                "type": "message",
                "role": "assistant",
                "content": [{"type": "output_text", "text": text}],
            },
        ],
    )


class Connection(network.Connection):
    """Use the actual provider reader. Replace only the HTTP boundary with a fixture."""

    def __init__(self, book, replies):
        super().__init__(
            SimpleNamespace(
                selected=book.store.selected,
                vault=book.vault,
                generation=1,
                access=lambda *, refresh: "synthetic-only",
                ready=lambda: None,
                unchanged=lambda: None,
            )
        )
        self.book, self.replies, self.sent = book, iter(replies), []
        self._visible_until = time.time() + 300
        self._visible_generation = 1

    def prepare(self):
        pass

    def generate(self, req, wire, seconds, *, provider_cache, validator):
        assert provider_cache and seconds == 90 and wire == contract.wire(req)
        slot = self.book.reconcile()["pending"]
        assert (
            slot
            and slot not in self.sent
            and self.book.attempts[slot]["body"] == digest(wire)
        )
        self.sent.append(slot)
        nxt = next(self.replies)
        encoded = nxt if type(nxt) is bytes else body(nxt)
        with patch.object(
            network, "request", return_value=(encoded, {"status": 200})
        ) as fake:
            result = super().generate(
                req, wire, seconds, provider_cache=provider_cache, validator=validator
            )
            fake.assert_called_once()
            assert (
                fake.call_args.args == ("generate",)
                and fake.call_args.kwargs["data"] == wire
            )
        return result


@contextmanager
def setup(replies, pilot_update=None):
    with f.folders() as root:
        st = Disk(root)
        st.binding.update(study=plan.STUDY, slots=plan.PLAN["roster"])
        st.enrollment["ceiling"] = 66
        new_dir(root / "records")
        book = budget.Book(st, vault=f.Vault())
        f.start(book)
        space = SimpleNamespace(store=st, check=lambda *args: None)
        initial = cells(use(1), change(2)) if pilot_update is None else pilot_update
        channel = Connection(book, [tap("Enter"), initial, *replies])
        yield dispatch.Runner(book, space, channel), root


def decision(p, number):
    k, _ = p.reserve()
    answer = p.choose(k, tap("B"))
    p.confirm(
        k,
        before=p.life.ready().current,
        delivered=answer,
        after=m.render(f"Scene {number}"),
        settled=True,
        at=p.life.at + 1,
    )
    ticket, request = p.reserve_update()
    sent, wire, packet = dispatch.encode(
        plan.SLOTS[2 * number + 1], p.life.ready(), actor=p
    )
    assert sent == request and packet["request"] == request.record()
    return ticket, request, json.loads(wire)["text"]["format"]["schema"]


def issued(count, *, prediction=False):
    p = Actor(plan.LIFE, m.render("Start"), 0)
    ticket, _req, _schema = decision(p, 1)
    additions = [note(f"Lamp {i}") for i in range(count)]
    if count and prediction:
        additions[-1] = IDEA
    p.receive(ticket, batch(*additions))
    p.commit()
    return p, *decision(p, 2)


def life(r, root, trace):
    return play.live(
        r, root, operations.child, trace, SETUP, MATCH, time.monotonic() + 1000
    )


def replay(r, root):
    return play.audit(
        r.book, root, operations.child, Trace(playback=True), SETUP, MATCH
    )


def receipt(r, n):
    return read(r.store.home / "receipts" / (plan.SLOTS[n].id + ".json"))


class Contract(unittest.TestCase):
    def test_original_counterexample_unchanged(self):
        _p, _t, req, _schema = issued(2)
        old = previous.Update(**vars(req))
        for bad in (batch(use(1), use(1)), batch(use(1), change(1))):
            self.assertTrue(previous.matches(old.schema, bad))
            with self.assertRaisesRegex(Refused, "duplicate"):
                previous.decode(old, bad)
        self.assertEqual(previous.VERSION, "p4-acquisition-v3")
        self.assertNotEqual(plan.PIN, enrolled.PIN)
        self.assertNotEqual(plan.STUDY, enrolled.STUDY)

    @unittest.skipIf(
        Draft202012Validator is None, "use the documented offline schema environment"
    )
    def test_exact_serialized_schema_stream_and_decoder_zero_through_three(self):
        for count in range(4):
            p, _t, req, schema = issued(count, prediction=True)
            Draft202012Validator.check_schema(schema)
            validate = Draft202012Validator(schema)
            self.assertEqual(count, req.references)
            self.assertEqual(req.predictions, (1,) if count else ())
            before = p.life.state.fingerprint()
            cases = [
                (batch(), True),
                (batch(LEARN, IDEA, LEARN), True),
                (batch(*[LEARN] * 4), False),
                (batch(None), False),
                (batch(note("", "statement")), False),
                (batch(note("..")), False),
                (batch(note("word", competing="")), False),
                (batch(dict(LEARN, slot=False)), False),
                (batch(dict(LEARN, slot=0.25)), False),
                (batch(use(1), use(1)), False),
                (batch(use(1), change(1)), False),
                (cells(), bool(count)),
                (cells(use(1), LEARN, LEARN), bool(count)),
                (cells(FAILED), bool(count)),
                (cells(use(1), use(2)), count >= 2),
                (cells(change(1), use(2), LEARN), count >= 2),
                (cells(use(1), change(2), use(3)), count == 3),
                (cells(LEARN, dict(FAILED, slot=2)), False),
                ({"edits": {"edit1": use(1)}}, False),
                ({"edits": dict(cells()["edits"], edit4=LEARN)}, False),
                (cells(dict(use(1), op="forget")), False),
            ]
            for n in range(1, 4):
                for edit in (use(n), change(n)):
                    for i in range(1, 4):
                        row = [None] * 3
                        row[i - 1] = edit
                        cases.append((cells(*row), i == n <= count))
                    for other in (use(n), change(n)):
                        cases.append((cells(edit, other), False))
            for index, (raw, valid) in enumerate(cases):
                with self.subTest(slots=count, case=index):
                    self.assertEqual(validate.is_valid(raw), valid)
                    cb = dispatch.Validation()
                    result = stream.parse(
                        req, body(raw), provider_cache=True, validator=cb
                    )
                    if valid:
                        contract.decode(req, raw)
                        self.assertEqual(result["action"], raw)
                        self.assertIsNone(cb.detail)
                    else:
                        with self.assertRaises(contract.Rejected):
                            contract.decode(req, raw)
                        self.assertEqual(
                            (result["fault"], result["phase"]),
                            ("invalid", "player-grammar"),
                        )
                        self.assertNotIn("action", result)
                        self.assertIn(cb.detail["code"], contract.CODES)
            self.assertEqual(p.life.state.fingerprint(), before)

    def test_actual_commits_and_recovery(self):
        for count in range(4):
            p, t, req, _ = issued(count, prediction=True)
            raw = (
                cells(
                    FAILED,
                    use(2) if count >= 2 else LEARN,
                    change(3) if count == 3 else LEARN,
                )
                if count
                else batch(IDEA, LEARN)
            )
            answer = stream.parse(
                req, body(raw), provider_cache=True, validator=dispatch.Validation()
            )
            p.receive(t, answer["action"])
            checkpoint = p.checkpoint()
            p.commit()
            copy = Acquisition.recover(p.life.origin, *checkpoint)
            self.assertEqual(copy.life.head, p.life.head)
            self.assertEqual(copy.life.records, p.life.records)
            with self.assertRaises(Refused):
                copy.commit()
            self.assertEqual(p.life.records[-2]["updates"]["raw"], raw)
            if count:
                self.assertEqual(p.life.state.beliefs[count]["version"], 2)
                self.assertEqual(p.life.state.beliefs[count]["confidence"], "unknown")
            if count >= 2:
                self.assertEqual(p.life.state.beliefs[count - 1]["uses"], 1)
            self.assertEqual(p.reserve()[1], copy.reserve()[1])

    def test_tamper_and_evidence_atomicity(self):
        p, t, _req, _ = issued(2)
        p.turn["choice"]["slots"].reverse()
        with self.assertRaises(Refused):
            p.receive(t, cells(use(1)))
        p, t, _req, _ = issued(2)
        with self.assertRaises(Refused):
            p.receive("foreign", batch())
        p, t, _req, _ = issued(2)
        with self.assertRaises(contract.Rejected):
            p.receive(t, cells(dict(FAILED)))
        with self.assertRaises(Refused):
            p.receive(t, batch())
        invention = note("No passage.", "statement")
        for raw, expected in (
            (cells(use(1), invention), [None, None]),
            (batch(LEARN, invention), [3, None]),
        ):
            p, t, _req, _ = issued(2)
            with patch.object(evidence, "verify", return_value=None):
                p.receive(t, raw)
            p.commit()
            packet = p.life.records[-2]["updates"]
            self.assertEqual([r["id"] for r in packet["results"]], expected)
            self.assertEqual(p.life.state.beliefs[2]["uses"], 0)


class RoundTrip(unittest.TestCase):
    def test_changed_pilot_projection_blocked_before_dispatch(self):
        original = dispatch.encode
        for index in (0, 1):

            def swap(slot, *a, index=index, **kw):
                req, wire, packet = original(slot, *a, **kw)
                if slot == plan.SLOTS[index]:
                    body = json.loads(wire)
                    content = body["input"][0]["content"]
                    content[1], content[2] = content[2], content[1]
                    wire = canonical(body)
                return req, wire, packet

            with setup([]) as (r, _root), patch.object(dispatch, "encode", swap):
                with self.assertRaisesRegex(Refused, "different pilot exposure"):
                    pilot.check(r.book, r)
                self.assertEqual(len(r.connection.inner.sent), index)
                self.assertEqual(len(r.book.attempts), index)

    def test_archived_slots_and_mixed_updates(self):
        for count in range(4):
            additions = [note(f"A light at {i}.") for i in range(count)]
            if count:
                additions[-1] = IDEA
            update = (
                cells(
                    FAILED,
                    use(2) if count > 1 else LEARN,
                    change(3) if count > 2 else LEARN,
                )
                if count
                else batch(IDEA, LEARN)
            )
            with (
                self.subTest(slots=count),
                setup(
                    [
                        tap("L"),
                        batch(*additions),
                        tap("R"),
                        update,
                        tap("B"),
                        batch(),
                        STOP,
                    ]
                ) as (r, root),
            ):
                pilot.check(r.book, r)
                trace = Trace()
                result = life(r, root, trace)
                saved = receipt(r, 5)
                self.assertEqual(saved["result"]["update"], update)
                shown = json.loads(saved["packet"]["request"]["text"].splitlines()[-1])
                self.assertEqual(len(shown["recollections"]), count)
                self.assertEqual(shown["input"], tap("R"))
                self.assertEqual(receipt(r, 7)["result"]["update"], batch())
                tape = rows(root / "player/events.jsonl")
                commits = [e["slot"] for e in tape if e["event"] == "commit"]
                self.assertEqual(commits, [plan.SLOTS[i].id for i in (3, 5, 7)])
                stored = [e["row"]["updates"] for e in tape if e["event"] == "intent"]
                self.assertEqual(stored[1]["raw"], update)
                self.assertEqual(stored[2]["edits"], [])
                self.assertEqual(
                    stored[1]["choice"]["slots"], [[i, 1] for i in range(count, 0, -1)]
                )
                if count:
                    self.assertIn([count, 2], stored[2]["choice"]["slots"])
                    self.assertIn(
                        "One light stayed on.",
                        receipt(r, 6)["packet"]["request"]["text"],
                    )
                with patch.object(r.connection, "generate", side_effect=AssertionError):
                    self.assertEqual(replay(r, root), result)
                self.assertEqual(len(trace.deliveries), 3)
                self.assertEqual(len(r.connection.inner.sent), 9)

    def test_repeated_json_member_fails_before_player_grammar(self):
        duplicate = '{"edits":{"edit1":null,"edit1":null,"edit2":null,"edit3":null}}'
        with setup([], opaque(duplicate)) as (r, _root):
            with self.assertRaises(network.Halt):
                pilot.check(r.book, r)
            result = receipt(r, 1)["result"]
            self.assertEqual(
                (result["fault"], result["phase"]), ("invalid", "output-json")
            )
            self.assertNotIn("rejection", result)
            self.assertNotIn(SECRET.encode(), canonical(result))
            self.assertNotIn(duplicate.encode(), canonical(result))
            self.assertEqual(r.book.summary()["remaining"], 0)
            self.assertEqual(len(r.connection.inner.sent), 2)

    def test_pilot_projections_and_no_seed(self):
        for response in (
            batch(),
            cells(use(1), use(2)),
            cells(change(1), use(2), LEARN),
        ):
            with setup([tap("L"), batch(), STOP], response) as (r, root):
                proof = pilot.check(r.book, r)
                self.assertEqual(proof, pilot.check(r.book))
                self.assertEqual(proof["shown"], 2)
                self.assertEqual(
                    proof["applied"],
                    sum(x is not None for x in response["edits"].values())
                    if type(response["edits"]) is dict
                    else 0,
                )
                with self.assertRaises(Refused):
                    pilot.check(r.book, r)
                action, update = [receipt(r, k)["packet"]["request"] for k in (0, 1)]
                exposure = [
                    json.loads(p["text"].splitlines()[-1])["recollections"]
                    for p in (action, update)
                ]
                self.assertEqual(exposure[0], exposure[1])
                self.assertEqual(len(exposure[1]), 2)
                self.assertEqual(action["views"][-1], update["views"][0])
                result = life(r, root, Trace())
                first = receipt(r, 2)["packet"]
                self.assertFalse(first["inputs"]["history"])
                self.assertFalse(first["inputs"]["context"]["turn"]["choice"]["slots"])
                self.assertNotIn("recollections", first["request"]["text"])
                self.assertNotIn("brass lamp", str(first))
                self.assertEqual(len(first["request"]["views"]), 1)
                self.assertEqual(result, replay(r, root))
                self.assertEqual(len(r.connection.inner.sent), 5)

    def test_privacy_safe_failure_through_http_reader_and_replay(self):
        for bad, code, index, slot in (
            (cells(use(1), use(1)), "duplicate-slot", 2, 1),
            (cells(use(1), note(SECRET, "inference", slot=1)), "duplicate-slot", 2, 1),
            (cells(use(2), use(1)), "wrong-position", 1, 2),
            (cells(None, None, use(3)), "absent-slot", 3, 3),
            (cells(dict(use(1), slot=999999)), "invalid-slot", 1, None),
            (cells(note("", "statement", slot=1)), "invalid-claim", 1, 1),
            (cells(FAILED), "unsuitable-prediction", 1, 1),
            (batch(*[LEARN] * 4), "edit-count", 4, 0),
        ):
            with (
                self.subTest(code=code),
                setup(
                    [
                        tap("B"),
                        batch(LEARN, LEARN),
                        tap("R"),
                        opaque(canonical(bad).decode()),
                    ]
                ) as (r, root),
            ):
                pilot.check(r.book, r)
                trace = Trace()
                result = life(r, root, trace)
                self.assertEqual(result["end"], "safety-stop")
                packet = receipt(r, 5)
                detail = {"code": code, "index": index, "slot": slot}
                self.assertEqual(packet["result"]["rejection"], detail)
                self.assertEqual(packet["result"]["http"]["status"], 200)
                self.assertNotIn("update", packet["result"])
                self.assertNotIn(SECRET.encode(), canonical(packet))
                self.assertEqual(
                    digest(canonical(packet)), r.book.receipts[plan.SLOTS[5].id]["hash"]
                )
                for v in r.book.attempts.values():
                    text = v["payload"]["request"]["text"]
                    self.assertNotIn("rejection", text)
                    self.assertNotIn(code, text)
                self.assertEqual(replay(r, root), result)
                self.assertEqual(len(trace.deliveries), 2)
                self.assertEqual(len(r.connection.inner.sent), 6)
                with self.assertRaises(network.Halt):
                    r.book.check()
                tampered = deepcopy(packet)
                tampered["result"]["rejection"]["slot"] = 0
                tampered["result"]["rejection"]["code"] = "other"
                atomic(
                    root / "receipts" / (plan.SLOTS[5].id + ".json"),
                    tampered,
                    replace=True,
                )
                with self.assertRaises(Refused):
                    replay(r, root)

    def test_no_new_request_on_interruption_or_rejection(self):
        with setup([tap("L"), batch(IDEA)]) as (r, root):
            pilot.check(r.book, r)
            trace = Trace()
            with (
                patch.object(Actor, "commit", side_effect=InterruptedError),
                self.assertRaises(InterruptedError),
            ):
                life(r, root, trace)
            tape = rows(root / "player/events.jsonl")
            with patch.object(r.connection, "generate", side_effect=AssertionError):
                recovered = play.recover_intent(r.book, tape)
            self.assertEqual(len(recovered["events"]), 2)
            self.assertEqual(len(trace.deliveries), 1)
            self.assertEqual(len(r.connection.inner.sent), 4)
            with self.assertRaises(Refused):
                life(r, root, trace)
        with setup([], cells(use(1), use(1))) as (r, root):
            with self.assertRaises(network.Halt):
                pilot.check(r.book, r)
            self.assertEqual(
                receipt(r, 1)["result"]["rejection"]["code"], "duplicate-slot"
            )
            self.assertEqual(r.book.summary()["remaining"], 0)
            with self.assertRaises(Refused):
                pilot.check(r.book, r)
            self.assertEqual(len(r.connection.inner.sent), 2)
