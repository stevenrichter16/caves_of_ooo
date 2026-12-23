import json
import time
import unittest
from dataclasses import replace
from unittest.mock import patch

from test_subscription_stream import completed, event

from campaign2 import budget, contract, dispatch, plan, store
from campaign2 import fixtures as f
from player_sim import player
from player_sim.controls import tap
from player_sim.origins import Public
from player_sim.storage import Refused, atomic
from sixway import design
from subscription import network, stream
from subscription import plan as original


def find(role, step=1):
    return next(s for s in plan.SLOTS if s.role == role and s.step == step)


class Projection(unittest.TestCase):
    def setUp(self):
        self.public = contract.pilot()
        self.first = Public(None, self.public.current, ())

    def test_A1_byte_identical_no_settings_or_game_knowledge(self):
        for n in (1, 80, 81, 100):
            slot = find("live", n)
            p = self.public if n > 1 else self.first
            req, wire = contract.encode(slot, p)
            old, baseline = original.checked(p, "curious", original.LIVES["E"][min(n, 80) - 1])
            self.assertEqual(req, old)
            self.assertEqual(wire, original.provider_cache(baseline))
            value = json.loads(wire)
            self.assertEqual(
                set(value),
                {"service_tier", "model", "store", "stream", "reasoning", "text", "input"},
            )
            self.assertFalse(value["store"])
            self.assertEqual(value["input"][0]["role"], "user")
            self.assertNotIn(slot.id, req.text)
            self.assertNotIn("starter-a", req.text)
            self.assertEqual(req.images, (p.previous, p.current) if n > 1 else (p.current,))

    def test_forbidden_input(self):
        for slot, p in (
            (find("pilot"), self.first),
            (find("notice"), self.first),
            (find("live"), replace(self.public, actions=self.public.actions * 9)),
            (find("change"), replace(self.public, actions=(dict(kind="stop", keys=[]),))),
            (replace(find("live"), origin="fake"), self.first),
        ):
            with self.assertRaises(Refused):
                contract.request(slot, p)
        for pos in ([1280, 100], ["species", 200], [-1, 0], [1, 2, 3]):
            with self.assertRaises(Refused):
                contract.request(find("crop"), self.first, position=pos)
        with self.assertRaises(Refused):
            contract.request(find("live"), self.first, position=[1, 2])

    def test_diagnostics_disjoint(self):
        crop = contract.request(find("crop"), self.first, position=[324, 411])
        change = contract.request(find("change"), self.public)
        self.assertIn(design.CONTROL, change.text)
        for req, out in (
            (crop, dict(identity="cannot tell", stage="young")),
            (change, dict(answer="nothing visible")),
        ):
            self.assertTrue(req.probe)
            self.assertNotIn("Carrot", req.text)
            self.assertEqual(contract.answer(req, out), out)
            with self.assertRaises(Refused):
                contract.actions(req, out)
            with self.assertRaises(Refused):
                contract.answer(req, {**out, "rationale": "unknown"})
            answer = stream.parse(
                req, completed(json.dumps(out)), provider_cache=True, validator=contract.answer
            )
            self.assertEqual(answer["action"], out)
            self.assertNotIn("never-save", str(answer))

    def test_queue_single_repeat_and_report(self):
        seq = contract.request(find("sequence_declare"), self.first, available=3)
        first = tap("DownArrow")
        value = dict(first, then=[first, first], intention="repeat")
        self.assertEqual(contract.actions(seq, value), (first,) * 3)
        silent = contract.request(find("deliberate"), self.first, available=3)
        self.assertEqual(silent, contract.request(find("live"), self.first))
        with self.assertRaises(Refused):
            contract.answer(silent, value)
        for bad in (
            dict(value, then=[first] * 3),
            dict(value, then=[dict(kind="pause", keys=[])]),
            dict(value, kind="stop", keys=[]),
            dict(value, intention="x" * 121),
            dict(value, intention="\n"),
            dict(value, keys=["X", "Y"]),
        ):
            with self.assertRaises(Refused):
                contract.actions(seq, bad)
        for kind in ("stop", "pause"):
            self.assertEqual(
                contract.actions(seq, dict(kind=kind, keys=[], then=[], intention=""))[0]["kind"],
                kind,
            )
        for n in (1, 2, 3):
            with self.assertRaises(Refused):
                contract.request(find("sequence", n), self.public, available=5 - n)
        one = contract.request(find("sequence", 3), self.public, available=1)
        self.assertEqual(one.schema, player.SCHEMA)
        self.assertNotIn("then", one.text)

    def test_reader_veto_before_action(self):
        q = contract.request(find("sequence"), self.first, available=3)
        valid = completed(json.dumps(dict(tap("C"), then=[])))
        self.assertEqual(stream.parse(q, valid, validator=contract.answer)["action"]["keys"], ["C"])
        self.assertTrue(stream.parse(q, valid)["fault"])
        for data in (
            event("response.output_text.delta", delta="{}"),
            valid[:-4],
            valid + valid,
            valid + event("response.failed"),
            event("response.refusal.done"),
            event("response.metadata", headers={"model": "alternate"}) + valid,
            completed("bad"),
            completed(model="alternate"),
            completed(json.dumps(dict(tap("C"), then=[dict(kind="tap", keys=["X", "Y"])]))),
        ):
            val = stream.parse(q, data, validator=contract.answer)
            self.assertTrue(val["fault"])
            self.assertNotIn("action", val)


class Session:
    def __init__(self, b):
        self.vault = b.vault
        self.selected = b.store.selected
        self.generation = 1
        self.expiry = time.time() + 2000

    def ready(self):
        pass

    unchanged = ready

    def access(self, *, refresh=True):
        return "EXAMPLE-SIMULATED-ACCESS"


class BoundDispatch(unittest.TestCase):
    def test_replay_and_failed_dispatch(self):
        for fault in (None, "quota", "timeout", "invalid", "interrupted"):
            with self.subTest(fault=fault), f.folders() as root, f.study(root) as study:
                b = budget.Book(study, vault=f.Vault())
                f.start(b)
                c = network.Connection(Session(b))
                cap = store.Capacity(study, volumes=[root], read_free=lambda _: 75 << 30)
                visits = []

                def send(route, **kw):
                    visits.append(route)
                    if route == "models":
                        return dict(models=[dict(slug=plan.PLAN["model"], visibility="list")])
                    self.assertEqual(route, "generate")
                    self.assertTrue(b.pending)
                    self.assertEqual(b.vault.get(budget.WATERMARK)["spent"], 1)
                    self.assertEqual(kw["seconds"], 90)
                    self.assertNotIn(b"prompt_cache_options", kw["data"])
                    if fault == "interrupted":
                        raise KeyboardInterrupt
                    if fault in ("quota", "timeout"):
                        raise network.Halt(fault)
                    return completed(
                        "broken" if fault else None,
                        usage=dict(input_tokens=17, output_tokens=2, total_tokens=19),
                    ), {}

                with patch.object(network, "request", side_effect=send):
                    r = dispatch.Runner(b, cap, c)
                    p = contract.pilot()
                    slot = b.next
                    if fault:
                        with self.assertRaises(
                            KeyboardInterrupt if fault == "interrupted" else network.Halt
                        ):
                            r.decide(slot, p)
                    else:
                        self.assertEqual(r.decide(slot, p)[1], tap("B"))
                    with self.assertRaises(Refused):
                        r.decide(slot, p)
                    self.assertEqual(visits, ["models", "generate"])
                restarted = budget.Book(study)
                result = dispatch.replay(restarted, slot, p)
                if fault == "interrupted":
                    self.assertIsNone(result)
                    self.assertEqual(restarted.summary()["unknown"], 1)
                else:
                    self.assertEqual(result["result"]["fault"], fault)
                    path = study.home / "receipts" / (slot.id + ".json")
                    result["result"]["usage"] = {"total_tokens": 0}
                    atomic(path, result, replace=True)
                    with self.assertRaises(Refused):
                        dispatch.replay(restarted, slot, p)
