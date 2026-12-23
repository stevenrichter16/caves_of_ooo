import base64
import json
import unittest
from dataclasses import replace
from unittest.mock import patch

from player_sim import player
from player_sim.controls import tap
from player_sim.storage import Refused, canonical, digest
from sixway import design, play
from subscription import archive, plan


class Parity(unittest.TestCase):
    def test_documented_examples(self):
        self.assertEqual(archive.fixtures(), {"fixtures": 8, "reversed": 6})

    def test_closed_roster(self):
        plan.preflight()
        self.assertEqual(len(plan.ALL), 195)
        self.assertEqual([d.case for d in plan.LIVES["E"][:1]], ["l05"])
        self.assertEqual(plan.LIVES["F"][-1].step, 80)
        self.assertEqual({d.case for d in plan.FIXED}, {f"s{i:02}" for i in (*range(1, 8), 11, 12)})
        for draw in (
            design.life_draw(2, 1),
            replace(plan.PILOT, seed=100),
            next(d for d in design.static_order() if d.case == "s08"),
        ):
            with self.assertRaises(Refused):
                plan.checked(plan.pilot(), "curious", draw)

    def test_pilot_has_only_synthetic_pictures(self):
        packet = plan.pilot()
        req, wire = plan.checked(packet, "curious", plan.PILOT)
        with self.assertRaises(Refused):
            plan.checked(replace(packet, actions=(tap("A"),)), "curious", plan.PILOT)
        body = json.loads(wire)
        self.assertFalse(body["store"])
        self.assertTrue(body["stream"])
        self.assertEqual(body["text"]["format"]["schema"], player.SCHEMA)
        self.assertEqual(body["reasoning"], {"effort": "low"})
        self.assertEqual(body["service_tier"], "default")
        self.assertEqual(body["prompt_cache_options"], {"mode": "explicit"})
        self.assertEqual(body["model"], "gpt-6.3-astra")
        self.assertEqual(
            set(body),
            {
                "input",
                "text",
                "store",
                "model",
                "stream",
                "service_tier",
                "reasoning",
                "prompt_cache_options",
            },
        )
        (message,) = body["input"]
        text, *images = message["content"]
        self.assertEqual(message["role"], "user")
        self.assertEqual(text, {"type": "input_text", "text": req.text})
        self.assertEqual([i["detail"] for i in images], ["original"] * 2)
        self.assertEqual(
            [base64.b64decode(i["image_url"].split(",")[1]) for i in images],
            [packet.previous, packet.current],
        )
        with self.assertRaises(Refused):
            plan.encode(replace(req, prior_reply="history"))

    def test_history_boundary_and_question(self):
        a = plan.pilot()
        live = plan.LIVES["E"][9]
        pkt = play.public_step(a.previous, a.current, [tap("Q")] + [tap("X")] * 8)
        req, _ = plan.checked(pkt, "curious", live)
        self.assertIn("oldest first: X, X, X, X, X, X, X, X\n", req.text)
        probe, wire = plan.checked(pkt, "curious", plan.FIXED[-1])
        self.assertTrue(probe.probe)
        self.assertEqual(json.loads(wire)["text"]["format"]["schema"], player.OBSERVATION)
        self.assertNotIn(player.CONTRACT, probe.text)
        with self.assertRaises(Refused):
            plan.checked(replace(pkt, actions=(dict(kind="stop", keys=[]),)), "curious", live)

    def test_fingerprint_is_insufficient(self):
        pkt = plan.pilot()
        draw = plan.PILOT
        req, wire = plan.checked(pkt, "curious", draw)
        expected = design.request(pkt, "curious", draw)
        original = plan.provider.encode(expected, draw, "generate")
        self.assertEqual(req.fingerprint(), expected.fingerprint())
        for reference in ((req.fingerprint(), digest(wire)), ("changed", digest(original))):
            with self.assertRaises(Refused):
                plan.checked(pkt, "curious", draw, reference=reference)
        for extra in (
            {"temperature": 1},
            {"tools": []},
            {"store": True},
            {"model": "other"},
            {"max_output_tokens": 1024},
            {"reasoning": {"effort": "high"}},
        ):
            bad = canonical({**json.loads(wire), **extra})
            with patch.object(plan, "encode", return_value=bad), self.assertRaises(Refused):
                plan.checked(pkt, "curious", draw)
