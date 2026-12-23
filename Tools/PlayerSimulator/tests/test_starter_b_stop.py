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


class RecordedMechanisms(unittest.TestCase):
    def test_converging_images_without_retroactive_match(self):
        from PIL import Image

        from Review.b_behavior import swapped

        def strip(*values):
            canvas = Image.new("RGB", (len(values), 1))
            for n, v in enumerate(values):
                canvas.putpixel((n, 0), (v, 0, 0))
            return canvas

        left, right = strip(0, 1, 2, 3), strip(5, 6, 7, 3)
        # The first disagreement switches both ways. The second converges to
        # a third value. A new difference on an equal pixel cannot count.
        self.assertEqual(
            swapped(left, right, strip(5, 4, 7, 3), strip(0, 4, 7, 8)),
            dict(changed_to_other=2, last_difference=2),
        )
        self.assertEqual(
            swapped(left, right, right, right), dict(changed_to_other=3, last_difference=0)
        )

    def test_no_evidence_from_after_queue(self):
        from Review.b_behavior import before_key

        with folders() as root:
            (root / "done.3").write_bytes(canonical(dict(visual=dict(at=1))))
            (root / "input.4").write_bytes(
                canonical(dict(before=dict(at=2.01), queued=2, down=2.05))
            )
            with self.assertRaisesRegex(Refused, "late pre-key"):
                before_key(root, 4)

    def test_service_fault_explains_single_observation_without_release(self):
        from player_sim.storage import rows
        from starter_b import budget, shutdown, store, watch

        study = SimpleNamespace(running=lambda: None)
        book = SimpleNamespace(store=study, closure=None, fault="auth-unavailable")
        capacity = object.__new__(store.Capacity)
        capacity.guard = lambda: budget.Book.check(book)
        guard = SimpleNamespace(st=study, last_full=0.0, space=capacity, recheck=lambda: None)
        state = dict(pref=dict(example="synthetic"), tree={})
        window = watch.Window(
            dict(timeout=50, max_gap=1, minimum=26, quiet=6), "", lambda *args: None
        )
        with folders() as root, patch.object(watch.domain, "read_domain", return_value=state):
            stream = root / "observations"
            with self.assertRaises(budget.Halt):
                watch.observe(
                    stream,
                    {},
                    0,
                    window,
                    lambda: shutdown.Guard.checkpoint(guard),
                    clock=lambda: 0.033,
                )
            self.assertEqual(len(rows(stream)), 1)
            self.assertEqual(rows(stream)[0]["state"], state)
            with self.assertRaisesRegex(Refused, "insufficient observation"):
                window.finish()
