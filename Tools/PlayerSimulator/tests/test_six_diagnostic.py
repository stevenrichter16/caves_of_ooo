import io
import unittest
from PIL import Image
from sixway.diagnostic import variants, VIEW
from player_sim.displays import difference


def png(changes):
    image = Image.new("RGB", VIEW)
    for p in changes:
        image.putpixel(p, (1, 2, 3))
    out = io.BytesIO()
    image.save(out, "PNG")
    return out.getvalue()


class Diagnostic(unittest.TestCase):
    def test_one_current_and_disjoint_regions(self):
        pre = png([(100, 80)])
        moving = png([(125, 80), (1100, 700)])
        current = png([(1100, 700)])
        (onset, still, motion), report = variants(pre, moving, current)
        self.assertEqual(still, current)
        self.assertEqual(motion, moving)
        self.assertEqual(report["cue_pixels"], 1)
        self.assertEqual(report["movement"], 1)
        self.assertEqual(difference(onset, current)["bounds"], (1100, 700, 1101, 701))
        self.assertEqual(difference(onset, png([]))["changed"], 0)
        self.assertIsNone(variants(pre, current, current))
        self.assertIsNone(variants(moving, moving, current))
        self.assertIsNone(variants(pre, pre, current))
