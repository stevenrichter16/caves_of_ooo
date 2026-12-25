"""Fast negative controls for the player boundary. No Unity process."""
import sys
import tempfile
import unittest
from pathlib import Path

from prepare import backend, private, new_root
from serve import parse
from audit import timeline, validate_batch


class BoundaryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory()
        root = Path(cls.tmp.name).resolve()
        cls.path = new_root(root / "independent")
        _, _, cls.store = backend(cls.path, create=True)
        from player_sim import controls
        cls.controls = controls

    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()

    def request(self, *words):
        return parse(list(words), self.controls, 6)

    @unittest.skipUnless(sys.platform == "darwin", "macOS clonefile")
    def test_new_frame_and_view_are_exact_independent_files(self):
        from clone_images import enable
        import serve
        from player_sim import transport
        s = self.store
        with tempfile.TemporaryDirectory(dir=self.path) as folder, enable():
            _, _, proxy = serve.backend(self.path)
            run = Path(folder)
            native = run / 'investigator' / 'test'
            for sub in (native, run / 'frames', run / 'views', run / 'player'):
                sub.mkdir(parents=True)
            proxy.atomic(run / 'operator.json', dict(scripts={}))
            self.assertIn("clone_images.py", s.read(run / 'operator.json')['scripts'])
            for i, data in enumerate((b'first', b'first', b'next'), 1):
                command, source = native / f"command.{i}", native / f"{i}.png"
                transport.atomic(command, dict(batch=i))
                self.assertEqual(i, s.read(command)['batch'])
                s.atomic(source, data)
                archive = run / 'frames' / (s.digest(data) + ".png")
                if not archive.exists():
                    transport.atomic(archive, data)
                self.assertEqual(data, s.safe(archive).read_bytes())
                self.assertFalse(archive.samefile(source))
                view = b"transformed-" + data
                rendered = run / 'views' / (s.digest(view) + ".png")
                if not rendered.exists():
                    transport.atomic(rendered, view)
                image = run / 'player' / source.name
                proxy.atomic(image, view)
                self.assertFalse(image.samefile(rendered))
                self.assertEqual(view, s.safe(image).read_bytes())
            with self.assertRaises(RuntimeError):
                proxy.atomic(image, view)
            self.assertEqual(view, image.read_bytes())
            # The only edits in this test are to disposable synthetic sources.
            source.write_bytes(b"changed")
            rendered.write_bytes(b"replaced")
            self.assertEqual(data, archive.read_bytes())
            self.assertEqual(view, image.read_bytes())
            with self.assertRaises(RuntimeError):
                proxy.atomic(run / 'player/4.png', view)
            self.assertFalse((run / 'player/4.png').exists())
        self.assertIs(serve.backend, backend)
        self.assertIs(transport.atomic, s.atomic)

    def test_clone_refuses_bad_sources_and_aliases_without_publishing(self):
        from clone_images import publish
        with tempfile.TemporaryDirectory(dir=self.path) as folder:
            src, dst = Path(folder) / "native", Path(folder) / "copy"
            with self.assertRaises(RuntimeError):
                publish(self.store, src, dst, b'expected')
            src.write_bytes(b'native')
            with self.assertRaises(RuntimeError):
                publish(self.store, src, dst, b'expected')
            self.assertFalse(dst.exists())
            dst.symlink_to(src)
            with self.assertRaises(self.store.Refused):
                publish(self.store, src, dst, b'native')
            self.assertEqual(b'native', src.read_bytes())

    def before_batch(self, run, store, *, same=True):
        from player_sim import transport
        import io
        from PIL import Image

        def sample(color):
            image = io.BytesIO()
            Image.new("RGB", (3, 2), color).save(image, "PNG")
            return image.getvalue()

        s = self.store
        run.joinpath("investigator").mkdir()
        store.atomic(run / "operator.json", dict(scripts={}))
        launch = s.uid()
        native = s.new_dir(run / "investigator" / launch)
        prior, incoming = native / "1.png", native / "before.2.png"
        a, b = sample("blue"), sample("blue" if same else "red")
        s.atomic(prior, a)
        s.atomic(native / "done.1", dict(batch=1, launch=launch, sha256=s.digest(a)))
        keys = ["X"]
        transport.atomic(native / "command.2", dict(batch=2, launch=launch, keys=keys))
        s.atomic(incoming, b)
        record = dict(launch=launch, batch=2, keys=keys, tick=10, ui="Normal",
                      pressed=True, released=True, queued=2.1, down=2.2, up=2.3,
                      before=dict(at=2.0, tick=10, ui="Normal", stable=True, sha256=s.digest(b)))
        s.atomic(native / "input.2", record)
        return prior, incoming, (native, launch, 2, keys, (3, 2), 1.0, 2.5)

    @unittest.skipUnless(sys.platform == "darwin", "macOS capture staging")
    def test_before_publication_preserves_both_captures(self):
        from incoming import enable
        from player_sim import transport
        import serve
        verify = transport.keyboard
        for same in (True, False):
            with self.subTest(same=same), tempfile.TemporaryDirectory(dir=self.path) as folder, enable():
                run = Path(folder)
                _, _, store = serve.backend(self.path)
                prior, current, args = self.before_batch(run, store, same=same)
                original, previous = current.read_bytes(), prior.read_bytes()
                first, previous_inode = current.stat(), prior.stat().st_ino
                entry = transport.keyboard(*args)
                self.assertEqual(entry, self.store.read(current.parent / "input.2"))
                self.assertEqual(first.st_ino != current.stat().st_ino, same)
                self.assertEqual(first.st_mtime_ns, current.stat().st_mtime_ns)
                self.assertEqual(previous_inode, prior.stat().st_ino)
                self.assertFalse(prior.samefile(current))
                self.assertEqual(prior.read_bytes(), previous)
                self.assertEqual(current.read_bytes(), original)
                self.assertFalse(list(current.parent.glob(".staging-*")))
                with self.assertRaises(RuntimeError):
                    transport.keyboard(*args)
                store.atomic(run / "closed.json", {})
                self.assertEqual(self.store.read(run / "closed.json")["before_clones"], [2] if same else [])
                self.assertIn("incoming.py", self.store.read(run / "operator.json")["scripts"])
                prior.write_bytes(b"altered synthetic source")
                self.assertEqual(current.read_bytes(), original)
            self.assertIs(transport.keyboard, verify)

    @unittest.skipUnless(sys.platform == "darwin", "macOS capture staging")
    def test_incoming_refusal_keeps_original(self):
        from unittest.mock import patch
        import incoming
        import serve
        from player_sim import transport
        for mode in ("bad source", "bad capture", "wrong launch", "closed", "readback"):
            with self.subTest(mode=mode), tempfile.TemporaryDirectory(dir=self.path) as folder, incoming.enable():
                run = Path(folder)
                _, _, store = serve.backend(self.path)
                prior, current, args = self.before_batch(run, store)
                if mode == "bad source":
                    prior.write_bytes(b"bad")
                if mode == "bad capture":
                    current.write_bytes(b"bad")
                if mode == "wrong launch":
                    args = (args[0], "b" * 32, *args[2:])
                if mode == "closed":
                    store.atomic(run / "closed.json", {})
                saved = current.read_bytes(), current.stat().st_ino
                exchange = incoming.exchange

                def fail_readback(a, b):
                    exchange(a, b)
                    if b.stat().st_ino != saved[1]:
                        b.write_bytes(b"simulated staging error")

                with patch.object(incoming, "exchange", fail_readback if mode == "readback" else exchange):
                    with self.assertRaises(RuntimeError):
                        transport.keyboard(*args)
                self.assertEqual((current.read_bytes(), current.stat().st_ino), saved)
                self.assertEqual(store.batches, [])
                self.assertEqual(bool(list(current.parent.glob(".staging-*"))), mode == "readback")

    @unittest.skipUnless(sys.platform == "darwin", "macOS capture staging")
    def test_staging_cannot_reopen_a_recording(self):
        import incoming
        import serve
        with tempfile.TemporaryDirectory(dir=self.path) as folder, incoming.enable():
            _, _, store = serve.backend(self.path)
            root = Path(folder)
            prior = root / "investigator" / "existing"
            prior.mkdir(parents=True)
            self.store.atomic(prior / "before.2.png", b"preserved")
            with self.assertRaises(RuntimeError):
                store.atomic(root / "operator.json", dict(scripts={}))
            self.assertIsNone(store.fresh)
            self.assertFalse((root / "operator.json").exists())
            self.assertEqual((prior / "before.2.png").read_bytes(), b"preserved")

    def test_no_inputs(self):
        self.assertEqual(self.request(), ("look", None, []))
        self.assertEqual(self.request("--last"), ("see", 6, []))
        self.assertEqual(self.request("--see", "1"), ("see", 1, []))
        self.assertEqual(self.request("--note", "Yesterday"), ("note", "Yesterday", []))

    def test_publishing_a_prediction_and_a_chord(self):
        self.assertEqual(self.request("--note", "left?", "Shift+Left", "4", "X"),
                         ("keys", "left?", [self.controls.tap("LeftShift", "LeftArrow"),
                                            self.controls.tap("Digit4"), self.controls.tap("X")]))

    def test_preflight_before_the_first_key(self):
        for words in (["Enter", "bad"], ["F12"], ["Shift+F12"], ["Down"] * 9, ["Ctrl++"],
                      ["Left+Right"], ["--see", "-1"], ["--see", "7"], ["--see", "../1"],
                      ["--note", "x" * 4001], ["--last", "Enter"], ["--break", "Enter"],
                      ["--note"], ["quit"], [True], ["--notes", "x"]):
            with self.subTest(words=words), self.assertRaises(ValueError):
                self.request(*words)

    def test_isolated_root(self):
        self.assertEqual(self.path, self.store.ROOT)
        self.assertFalse(self.store.LEGACY.exists())
        self.assertEqual(private(self.path), self.path)
        alias = self.path.parent / "alias"
        alias.symlink_to(self.path)
        with self.assertRaises(RuntimeError):
            private(alias)
        with self.assertRaises(FileExistsError):
            new_root(self.path)


class EvidenceTests(unittest.TestCase):
    @staticmethod
    def pair(op, after, at, frame, arg=None, chords=()):
        return [
            dict(event='request', at=at, op=op, after=after, argument=arg, chords=list(chords)),
            dict(event='issued', at=at + 1, op=op, origin=after, frame=frame,
                 end=after + len(chords) + (op == 'look')),
        ]

    def test_estimate_counts_only_view_to_unannotated_input(self):
        history = [
            *self.pair('see', 1, 10, 1, 1),
            *self.pair('keys', 1, 13, 3, chords=[['X'], ['Escape']]),
            *self.pair('keys', 3, 19, 4, 'hypothesis', [['G']]),
            *self.pair('keys', 4, 81, 5, chords=[['I']]),
            *self.pair('break', 5, 84, None),
            *self.pair('keys', 5, 87, 6, chords=[['R']]),
            *self.pair('see', 6, 89, 2, 2),
            *self.pair('keys', 6, 150, 7, chords=[['LeftShift', 'Comma']]),
            dict(event='end', at=157, after=7),
        ]
        frames, offered, results = timeline(history)
        self.assertEqual(frames[2], ('tap', ['X']))
        self.assertEqual(frames[-1], ('quit', []))
        self.assertEqual(offered, {1, 2, 3, 4, 5, 6, 7})
        self.assertEqual(results['estimate_s'], 62)
        self.assertEqual(results['annotated_s'], 5)
        self.assertEqual(results['over_minute_s'], 61)
        self.assertEqual(results['taps'], 6)
        self.assertEqual(results['bursts'], 1)
        self.assertEqual(results['service_s'], 8)

    def test_no_credit_for_unfinished_or_contradictory_sequences(self):
        tap = self.pair('keys', 1, 3, 2, chords=[['I']])
        for history in (tap, tap[:1], tap * 2, [tap[1]], self.pair('see', 1, 4, 2, 2),
                        [tap[0], dict(tap[1], frame=1)], [tap[0], dict(tap[1], at=2)]):
            with self.subTest(history=history), self.assertRaises(RuntimeError):
                timeline(history)
        self.assertEqual(timeline(tap[:1], closed=False)[2]['taps'], 0)

    def test_no_credit_for_mismatched_consumption(self):
        identity = dict(launch='a', batch=2, choice='c1', key_ids=['a.2.0'])
        events = [dict(identity, event=name) for name in
                  ('selected', 'queued', 'dispatched', 'consumed', 'driver_completed')]
        events[0].update(protocol=2, keys=['I'], kind='tap')
        events[3].update(level='Unity keyboard only', down=2, up=3)
        gate = dict(clock=4, ui='Normal', stable=True, turn=True, pending=False, fx=False)
        events[4].update(gate=dict(gate, wait={'status': 'settled'}), frame='hash',
                         late=False, readiness='settled')
        entry = dict(identity, receipt=dict(gate, launch='a', batch=2, keys=['I'],
                                          status='driver_completed', sha256='hash'))
        self.assertEqual(validate_batch(events, entry, 2, 'a', 'tap', ['I']), entry['receipt'])
        with self.assertRaises(RuntimeError):
            validate_batch(events, entry, 2, 'a', 'tap', ['X'])
        for missing in range(5):
            with self.assertRaises(RuntimeError):
                validate_batch(events[:missing] + events[missing+1:], entry, 2, 'a', 'tap', ['I'])
        events[3]['up'] = 5
        with self.assertRaises(RuntimeError):
            validate_batch(events, entry, 2, 'a', 'tap', ['I'])


if __name__ == "__main__":
    unittest.main()
