import unittest
from copy import deepcopy
from itertools import product

from player_sim import local, player, replay, session
from player_sim.controls import tap
from player_sim.storage import Refused, config, read


class Settings(unittest.TestCase):
    def test_four_combinations_cross_without_implicit_viewport(self):
        cfg = config()
        for interest in cfg["profiles"]:
            self.assertEqual(session.dry_plan(cfg, interest, 3)["viewport"], [1280, 800])
        plans = {
            (i, v): session.dry_plan(cfg, i, 3, viewport=v)
            for i, v in product(cfg["profiles"], player.VIEWPORTS)
        }
        self.assertEqual(len(plans), 4)
        for (a, x), (b, y) in product(plans, repeat=2):
            delta = {k for k in plans[a, x] if plans[a, x][k] != plans[b, y][k]}
            self.assertEqual(
                delta, ({"profile"} if a != b else set()) | ({"viewport"} if x != y else set())
            )
        neutral = player.present(b"frame", [])
        idea = cfg["profiles"]["livelihood"]
        changed = player.present(b"frame", [], idea)
        self.assertEqual(changed.text.replace(idea + "\n", ""), neutral.text)
        self.assertEqual(neutral.images, changed.images)

    def test_matrix_is_independent_and_never_pads(self):
        past = [(b"earlier", tap("LeftShift", "M")), (b"recent", tap("LeftCtrl", "K"))]
        for k, p in product((0, 1, 8), (True, False)):
            with self.subTest(keys=k, previous=p):
                req = player.present(b"now", past, limit=k, previous=p)
                state = session.state(past, "", player.context(history=k, previous=p))
                self.assertEqual(len(state["recent"]), min(k, 2))
                self.assertEqual(req.images, (b"recent", b"now") if p else (b"now",))
                self.assertEqual("LeftCtrl+K" in req.text, k > 0)
                self.assertEqual("LeftShift+M" in req.text, k > 1)
                self.assertIsNone(req.prior_reply)
                self.assertEqual(len(player.present(b"now", [], limit=k, previous=p).images), 1)

    def test_baseline_contract_and_wire_unchanged(self):
        run = replay.FIXTURES / "r07"
        req = replay.branch(run, 31)
        self.assertEqual(req, player.present(req.images[0], [], limit=8, previous=True))
        self.assertEqual(
            req.fingerprint(), "6823df5c3e792833bf0670d895887a969064ac619944c1730fd2d52ef3847ccb"
        )
        recorded = read(run / "player/31.json")
        self.assertEqual(session.packet_digest(req, local.settings(1)), recorded["wire"])

    def test_unsupported_treatments_fail(self):
        for kwargs in (
            dict(history=7),
            dict(layout="other"),
            dict(previous=1),
            dict(history=False),
            dict(layout="turns", previous=False),
            dict(layout="turns", history=0),
            dict(viewport=[640, 400]),
            dict(viewport=[1280.0, 800]),
        ):
            with self.subTest(kwargs=kwargs), self.assertRaises(Refused):
                session.dry_plan(config(), "curious", 1, **kwargs)
        invalid = deepcopy(player.context())
        invalid["notes"] = "canary"
        with self.assertRaises(Refused):
            player.checked_context(invalid)
