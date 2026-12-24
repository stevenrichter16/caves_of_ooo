"""Fast negative controls for the player boundary. No Unity process."""
import tempfile
import unittest
from pathlib import Path

from prepare import backend, private, new_root
from serve import parse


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


if __name__ == "__main__":
    unittest.main()
