"""Small disposable negatives for the interrupted B reader. No recording or account needed."""

import os
import unittest
from pathlib import Path
from runpy import run_path
from types import SimpleNamespace
from unittest.mock import patch

from campaign2.fixtures import folders
from player_sim.storage import Refused, canonical, digest
from Review import b_interruption as audit
from Review import b_review as pages
from run_campaign2 import readonly


class Interrupted(unittest.TestCase):
    def test_only_two_shutdown_prefixes_and_never_a_thirteenth_seal(self):
        with folders() as root:
            items = [dict(previous=str(n), kind="reserve") for n in range(37)]
            full = SimpleNamespace(items=items, path=root / "journal", _check=lambda: None)
            study = SimpleNamespace(journal=lambda name: full)
            full.path.write_bytes(b"".join(canonical(item) + b"\n" for item in items))
            with patch.object(audit, "log", return_value=[dict(head="33")]):
                for count in (11, 12):
                    released = audit.Released(study, count)
                    self.assertEqual(len(released.journal("stability").items), 3 * count)
                    self.assertEqual(released.prefix.head, str(3 * count))
                    self.assertIs(released.journal("events"), full)
                self.assertEqual(len(full.items), 37)
                for count in (10, 13):
                    with self.assertRaises(Refused):
                        audit.Released(study, count)
                full.path.write_bytes(full.path.read_bytes() + b"{}\n")
                with self.assertRaises(Refused):
                    audit.Released(study, 12)

    def test_sample_cannot_be_replaced_by_later_matching_values(self):
        with folders() as root:
            sample = root / "sample"
            state = dict(pref=None)
            event = dict(reading=0.01, at=0.03, state=state, hash=audit.domain.hashed(state))
            raw = canonical(event) + b"\n"
            receipt = dict(settings={}, last="a" * 32, restored=False)
            with patch.object(audit, "SAMPLE", digest(raw)):
                sample.write_bytes(raw)
                self.assertEqual(audit.check_sample(sample, receipt), event)
                for change in (raw + raw, canonical(dict(event, at=26)) + b"\n"):
                    sample.write_bytes(change)
                    with self.assertRaises(Refused):
                        audit.check_sample(sample, receipt)

    def test_first_reading_uses_only_presented_images_and_real_actions(self):
        with folders() as root:
            home = root / "study"
            (home / "blobs").mkdir(parents=True)
            sha = digest(b"public")
            (home / "blobs" / (sha + ".png")).write_bytes(b"public")
            st = SimpleNamespace(home=home, image=lambda _: None)
            key = dict(kind="tap", keys=["LeftArrow"])
            packet = dict(
                inputs=dict(history=[key], current=sha, previous=None),
                request=dict(views=[sha], private="omit"),
            )
            events = [dict(event="view", history=[key], attention="omit")]
            failed = pages.public_card(st, packet, [*events, dict(event="withheld")])
            self.assertEqual(failed["images"], [["Current", "../study/blobs/" + sha + ".png"]])
            self.assertIsNone(failed["detail"])
            self.assertIn("No delivery", failed["caption"])
            self.assertNotIn(b"omit", canonical(failed))
            paused = pages.public_card(
                st, packet, [*events, dict(event="select", action=dict(kind="pause", keys=[]))]
            )
            self.assertTrue(paused["caption"].startswith("pause"))
            for changed in (events, [dict(event="view", history=[]), dict(event="withheld")]):
                with self.assertRaises(Refused):
                    pages.public_card(st, packet, changed)

    def test_guard_no_connection_launch_credentials_or_overwrite(self):
        guard = run_path(str(Path(pages.__file__).with_name("starter-a.py")))["Guard"](readonly)
        guard.target = Path("/example")
        flags = os.O_WRONLY | os.O_CREAT | os.O_EXCL | os.O_NOFOLLOW
        guard("open", ("/example", "xb", flags))
        for event, args in (
            ("socket.connect", ()),
            ("subprocess.Popen", ()),
            ("import", ("keyring",)),
            ("open", ("/different", "xb", flags)),
            ("open", ("/example", "wb", flags | os.O_TRUNC)),
            ("os.remove", ("/example",)),
        ):
            with self.assertRaises(RuntimeError):
                guard(event, args)
