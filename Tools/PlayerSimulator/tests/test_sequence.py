"""Full fake isolation sequence including cold checkpoints and the final gate."""

import gzip
import io
import plistlib
import tempfile
import unittest
from contextlib import contextmanager, redirect_stdout
from pathlib import Path
from unittest.mock import patch

from player_sim import isolation_review, mac
from player_sim.checkpoints import FIELDS, verify_resume
from player_sim.storage import Refused, append, atomic, config, digest, new_dir, uid


class Sequence(unittest.TestCase):
    def test_five_launch_gate_and_deleted_evidence(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp).resolve()
            cfg = config()

            def domain(label):
                return root / label, root / (label + ".plist")

            @contextmanager
            def game(_cfg, build, run, viewport, resume):
                label = build["bundle"]
                folder, prefs = domain(label)
                game_id = label * 32
                if not resume:
                    slot = new_dir(new_dir(new_dir(folder) / "Saves") / game_id)
                    atomic(slot / "Quick.json", dict(Turn=2, GameID=game_id, ActiveZoneID="zone"))
                    atomic(slot / "Quick.sav.gz", gzip.compress(b"save"))
                    atomic(prefs, plistlib.dumps({"CavesOfOoo.LastGameID": game_id}))
                else:
                    verify_resume(folder, resume)
                state = dict.fromkeys(FIELDS, label)
                state.update(
                    game=game_id,
                    tick=2,
                    zone="zone",
                    lastGame=game_id,
                    discovered=game_id,
                    pending=False,
                    launch=uid(),
                    sha256=digest(b"png"),
                )
                atomic(run / "frames" / (state["sha256"] + ".png"), b"png")

                class Fake:
                    def send(self, key=None):
                        pos = {**state}
                        if key and key["keys"] == ["Enter"]:
                            pos["tick"] = 1
                        append(run / "investigator/receipts.jsonl", receipt=pos)

                f = Fake()
                f.send()
                yield f, None
                f.send()

            with (
                patch.object(mac, "ROOT", root),
                patch.object(mac, "game", game),
                patch.object(mac.build, "domain_paths", domain),
                patch.object(mac, "git", return_value="test"),
                patch.object(
                    mac.build, "create", return_value=[dict(bundle="a"), dict(bundle="b")]
                ),
                redirect_stdout(io.StringIO()),
            ):
                gate = mac.isolate(cfg)
                self.assertEqual(mac.require_isolated(cfg), gate)
                with self.assertRaisesRegex(Refused, "missing launch journal"):
                    isolation_review.review(cfg)
                next(root.glob("iso-*/4-B/frames/*.png")).unlink()
                with self.assertRaises((Refused, FileNotFoundError)):
                    mac.require_isolated(cfg)
