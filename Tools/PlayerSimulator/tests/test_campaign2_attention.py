import unittest

from PIL import Image, ImageChops, ImageDraw

from campaign2 import attention as a
from campaign2 import contract, plan
from player_sim.controls import tap
from player_sim.storage import Refused


def scene():
    im = Image.new("RGB", a.VIEW, (10, 25, 56))
    d = ImageDraw.Draw(im)
    for x in range(15, 1240, 57):
        for y in range(20, 775, 86):
            d.rectangle((x, y, x + 18, y + 14), fill=(205, 200, 60))
    d.text((10, 12), "Deliberately tiny lettering", fill="white")
    return im


class Attention(unittest.TestCase):
    def setUp(self):
        self.im = scene()
        self.raw = a.png(self.im)
        self.moves = [tap("RightArrow")] * 12

    def test_full_bypass_previous_exact_and_history(self):
        for limited in (True, False):
            v = a.Attention(limited)
            first, meta = v.view(self.raw, [])
            second, nextmeta = v.view(self.raw, self.moves)
            self.assertEqual(second.previous, first.current)
            self.assertEqual(second.actions, tuple(self.moves[-8:]))
            self.assertEqual(nextmeta["previous"], meta["presented"])
            self.assertEqual(first.current == self.raw, not limited)
            self.assertEqual(len(meta["boxes"]), 2 * int(limited))
            if limited:
                for box in meta["boxes"]:
                    self.assertEqual(
                        self.im.crop(box).tobytes(), a.decode(first.current).crop(box).tobytes()
                    )

    def test_private_mutation_after_mask_and_future(self):
        for name in ("private", "unseen name", "target", "outcome", "future"):
            state = dict(receipt=name, future=scene(), path=name)
            v = a.Attention(True)
            p, m = v.view(self.raw, [])
            self.im.putpixel((0, 0), (145, 1, 2))
            state["receipt"] = None
            slot = next(s for s in plan.SLOTS if s.origin == "w1-limited")
            _, wire = contract.encode(slot, p)
            duplicate = a.Attention(True)
            q, n = duplicate.view(self.raw, [])
            self.assertEqual(m, n)
            self.assertEqual(wire, contract.encode(slot, q)[1])
            self.assertNotIn(name.encode(), wire[:200])

    def test_shift_limited_revisit_change_and_cooldown(self):
        v = a.Attention(True)
        v.view(self.raw, [])
        self.assertEqual(v.view(self.raw, self.moves)[1]["shift"], "bounded")
        old = v.centers
        other = self.im.copy()
        ImageDraw.Draw(other).rectangle((1100, 0, 1279, 159), fill="white")
        p, m = v.view(a.png(other), self.moves)
        self.assertEqual(m["shift"], "change")
        self.assertLessEqual(a.distance(v.centers[0], old[0]), 1)
        self.assertTrue(any(r[2] > 1100 and r[1] < 160 for r in m["boxes"]))
        self.assertEqual(v.view(self.raw, self.moves)[1]["shift"], "bounded")
        self.assertEqual(v.view(self.raw, self.moves)[1]["shift"], "bounded")
        self.assertEqual(v.view(self.raw, self.moves)[1]["shift"], "bounded")
        p, m = v.view(self.raw, [dict(kind="pause", keys=[])])
        self.assertEqual(m["shift"], "pause")

    def test_repetition_weather_scroll_change_and_history(self):
        moved = ImageChops.offset(self.im, 24, 0)
        weather = self.im.copy()
        d = ImageDraw.Draw(weather)
        for x in range(0, 1280, 17):
            y = (x * 19) % 790
            d.line((x, y, x, y + 6), fill="white", width=1)
        for im in (self.im, weather, moved):
            self.assertFalse(a.interruption(self.raw, a.png(im))["interrupt"])
        menu = self.im.copy()
        ImageDraw.Draw(menu).rectangle((325, 512, 840, 537), fill="white")
        self.assertTrue(a.interruption(self.raw, a.png(menu))["interrupt"])
        v = a.Attention(False)
        v.view(self.raw, [])
        p, _ = v.view(self.raw, [tap("C")])
        q, _ = v.view(self.raw, [tap("C"), tap("C")])
        self.assertEqual(p.current, q.current)
        self.assertNotEqual(p.actions, q.actions)
        with self.assertRaises(Refused):
            v.view(self.raw, [dict(kind="stop", keys=[])])
