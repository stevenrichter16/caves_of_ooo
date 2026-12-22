import base64
import io
import json
import shutil
import tempfile
import unittest
import zlib
from pathlib import Path
from unittest.mock import patch

from PIL import Image, PngImagePlugin

from player_sim import local, pixels, replay, reports
from player_sim.controls import normalize
from player_sim.player import present
from player_sim.storage import Refused, atomic, canonical, config, digest, read, rows


def png(im, **options):
    stream = io.BytesIO()
    im.save(stream, "PNG", **options)
    return stream.getvalue()


class Pixels(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.run = Path(tmp.name).resolve() / "r07"
        shutil.copytree(replay.FIXTURES / "r07", self.run)
        self.journal = self.run / "decisions.jsonl"
        self.events = rows(self.journal)
        self.record = next(e for e in self.events if "frame" in e)
        self.original = replay.image(self.run, self.record["view"])
        self.raw = replay.image(self.run, self.record["frame"], "frames")
        self.im = Image.open(io.BytesIO(self.original))
        self.addCleanup(self.im.close)

    def register(self, replacement):
        self.record["view"] = digest(replacement)
        atomic(self.run / "views" / (self.record["view"] + ".png"), replacement)
        atomic(self.journal, b"".join(canonical(r) + b"\n" for r in self.events), replace=True)

    def test_independent_encodings_verified_but_wire_uses_archived_bytes(self):
        other = png(self.im, compress_level=0)
        self.assertNotEqual(self.original, other)
        self.assertNotEqual(digest(self.original), digest(other))
        archived = replay.branch(self.run, 31)
        self.assertEqual(archived.images, (self.original,))
        for data in (self.original, other):
            pixels.verify(self.raw, data, self.im.size)
            payload = json.loads(local.payload(present(data, []), local.settings(2)))
            self.assertEqual(base64.b64decode(payload["messages"][0]["images"][0]), data)
        self.register(other)
        self.assertEqual(replay.batches(self.run, self.im.size)[0][0][-1], other)
        # The changed registration still contradicts the original model request.
        with self.assertRaises(Refused):
            replay.playback(self.run)

    def test_equivalent_replacement_under_original_digest_is_rejected(self):
        other = png(self.im, compress_level=0)
        for field, folder, original in (
            ("view", "views", self.original),
            ("frame", "frames", self.raw),
        ):
            path = self.run / folder / (self.record[field] + ".png")
            with self.subTest(field=field):
                self.assertNotEqual(original, other)
                atomic(path, other, replace=True)
                with self.assertRaisesRegex(Refused, "altered " + folder):
                    replay.playback(self.run)
                atomic(path, original, replace=True)

    def test_one_reregistered_pixel_fails_the_transform(self):
        red, green, blue = self.im.getpixel((0, 0))
        self.im.putpixel((0, 0), (red ^ 1, green, blue))
        self.register(png(self.im))
        with self.assertRaisesRegex(Refused, "r07.*batch 1.*pixel"):
            replay.playback(self.run)

    def test_raw_alpha_and_metadata_are_stripped_while_delivery_is_strict(self):
        info = PngImagePlugin.PngInfo()
        info.add_text("private", "do not send")
        alpha = png(self.im.convert("RGBA"), pnginfo=info)
        pixels.verify(alpha, normalize(alpha, self.im.size), self.im.size)
        invalid = [
            png(self.im, pnginfo=info),
            png(self.im.convert("RGBA")),
            png(self.im.convert("P")),
            png(self.im.resize((180, 320))),
            png(self.im, save_all=True, append_images=[Image.new("RGB", self.im.size)]),
            self.original[:-2],
            self.original + b"trailing",
            b"GIF89a",
            self.original[:30] + bytes([self.original[30] ^ 1]) + self.original[31:],
            b"x" * 6_000_001,
        ]
        for data in invalid:
            with self.subTest(size=len(data)), self.assertRaises(Refused):
                pixels.verify(self.raw, data, self.im.size)
        with self.assertRaises(Refused):
            pixels.verify(self.raw, self.original, self.im.size, version="unknown")
        with patch.object(local, "endpoint") as send, self.assertRaises(Refused):
            local.LocalVision(config(), local.settings(1), 1).decide(present(invalid[0], []))
        send.assert_not_called()

    def test_extra_deflate_stream_inside_correctly_checksummed_idat(self):
        raw = self.original
        off = raw.index(b"IDAT")
        length = int.from_bytes(raw[off - 4 : off], "big")
        block = raw[off : off + length + 4] + zlib.compress(b"hidden")
        extra = (len(block) - 4).to_bytes(4, "big") + block + zlib.crc32(block).to_bytes(4, "big")
        data = raw[: off - 4] + extra + raw[off + length + 8 :]
        with self.assertRaises(Refused):
            pixels.verify(self.raw, data, self.im.size)

    def test_wire_action_and_seal_tampering_breaks_the_chain(self):
        for filename, key in (
            ("player/31.json", "step"),
            ("calls.jsonl", "action"),
            ("player/31.json", "wire"),
            ("calls.jsonl", "request"),
            ("observer/sealed.json", "sha256"),
        ):
            path = self.run / filename
            before = path.read_bytes()
            row = read(path)
            row[key] = {"kind": "tap", "keys": ["X"]} if key == "action" else "altered"
            atomic(path, row, replace=True)
            with self.subTest(key=key), self.assertRaises(Refused):
                reports.generate(self.run)
            atomic(path, before, replace=True)
