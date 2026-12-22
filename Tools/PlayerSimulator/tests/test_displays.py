import io
import tempfile
import unittest
from unittest.mock import patch
from pathlib import Path

from PIL import Image

from player_sim import displays
from player_sim.storage import Refused, atomic, digest


def example():
    screen = Image.new("RGB", (40, 30))
    screen.putpixel((3, 4), (1, 0, 0))
    screen.putpixel((5, 3), (0, 0, 2))
    buffer = io.BytesIO()
    screen.save(buffer, "PNG", compress_level=8)
    return buffer.getvalue()


class Displays(unittest.TestCase):
    def test_weather_needs_same_current_fixed_phase_and_no_other_scene_change(self):
        def png(x=0):
            im = Image.new("RGB", (5, 4))
            im.putpixel((x, 0), (5, 2, 1))
            buf = io.BytesIO()
            im.save(buf, "PNG")
            return buf.getvalue()

        world = dict.fromkeys(
            (
                "game",
                "character",
                "seed",
                "zone",
                "tick",
                "x",
                "y",
                "inventory",
                "pools",
                "hp",
                "ui",
            ),
            1,
        )
        data = dict.fromkeys(
            ("tick", "ui", "pause", "journal", "guide", "saving", "effect", "readyTurn"), 1
        )
        prior, current = png(0), png(1)
        public = displays.origins.Public(prior, current, ())
        frames = {}
        for n in (1, 2):
            for code in "ABCDR":
                phase = 7 if code in "AR" and n == 1 else 8
                sample = dict(data, wet=True, drops=code != "C", phase=phase)
                frames[n, code] = [
                    png(2) if code == "C" else prior if phase == 7 else current,
                    sample,
                ]

        def pair():
            return displays.weather_pair(
                Path("/example"), 2, (5, 4), public, split_x=4, changed=False
            )

        with (
            patch.object(displays, "read", return_value=world),
            patch.object(displays, "still", side_effect=lambda d, n, v, c: frames[n, c]),
        ):
            arms, facts = pair()
            self.assertEqual(arms["fixed"], (current, current))
            self.assertTrue(facts["ambient_equals_fixed"])
            self.assertEqual(facts["between"]["fixed"], 0)
            for n, code in ((1, "R"), (2, "C"), (2, "D")):
                with (
                    self.subTest(code=code),
                    patch.dict(frames, {(n, code): [png(3), frames[n, code][1]]}),
                    self.assertRaises(Refused),
                ):
                    pair()
            frames[1, "B"][1]["phase"] += 1
            with self.assertRaises(Refused):
                pair()

    def test_one_bit_any_channel_and_bounds(self):
        source = example()
        changed, spec = displays.mockup(source, (10, 10, 20, 20), copy=(0, 0, 10, 10))
        self.assertEqual(spec["difference"], dict(changed=2, bounds=(13, 13, 16, 15)))
        self.assertEqual(source, example())
        self.assertEqual(displays.difference(source, changed, (0, 0, 10, 10))["changed"], 0)
        with self.assertRaises(Refused):
            displays.verify_cue(source, changed, (14, 14, 20, 20))

    def test_no_content_covered_no_resizing_or_unseen_change(self):
        for box, copy in [
            ((0, 0, 10, 10), (0, 0, 10, 10)),
            ((1, 1, 11, 11), (0, 0, 10, 10)),
            ((10, 10, 20, 20), (0, 0, 7, 6)),
            ((10, 10, 20, 20), (10, 10, 20, 20)),
            ((10, 10, 20, 20), (-1, 0, 9, 10)),
        ]:
            with self.subTest(box=box), self.assertRaises(Refused):
                displays.mockup(example(), box, copy=copy)

    def test_pre_dispatch_and_override_require_the_original_launch_and_bytes(self):
        with tempfile.TemporaryDirectory() as folder:
            d = Path(folder).resolve()
            data = example()
            sample = dict(stable=True, sha256=digest(data))
            atomic(d / "done.7", dict(batch=7, launch=d.name, variants=[sample] * 4))
            atomic(d / "input.7", dict(batch=7, launch=d.name, before=sample))
            for f in ("variant.7.D.png", "before.7.png"):
                atomic(d / f, data)
            self.assertEqual(
                displays.refresh(d, 7, [40, 30]), displays.still(d, 7, [40, 30], "D")[0]
            )
            for f in ("variant.7.D.png", "before.7.png"):
                atomic(d / f, data + b"X", replace=True)
            with self.assertRaises(Refused):
                displays.refresh(d, 7, [40, 30])
            with self.assertRaises(Refused):
                displays.still(d, 7, [40, 30], "D")
