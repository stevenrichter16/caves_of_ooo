"""Full fake isolation sequence including cold checkpoints and the final gate."""

import gzip
import io
import plistlib
import tempfile
import unittest
from contextlib import contextmanager, redirect_stdout
from pathlib import Path
from unittest.mock import patch
from fake_clock import sample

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
                    **sample(),
                    stable=True,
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
                receipts = next(root.glob("iso-*/4-B/investigator/receipts.jsonl"))
                recorded = receipts.read_bytes()
                atomic(
                    receipts, recorded.replace(b'"pending":false', b'"pending":true'), replace=True
                )
                with self.assertRaisesRegex(Refused, "isolation receipts"):
                    mac.require_isolated(cfg)
                atomic(receipts, recorded, replace=True)
                with self.assertRaisesRegex(Refused, "missing launch journal"):
                    isolation_review.review(cfg)
                # A newer proof supersedes the live gate, never the historical roster.
                campaign = new_dir(root / "archived")
                attempt = new_dir(campaign / "attempt")
                entry = dict(run=attempt.name, game=cfg["game"], isolation=gate["sha256"])
                append(campaign / "roster.jsonl", **entry)
                atomic(attempt / "manifest.json", entry)
                atomic(mac.isolation_key(cfg), {}, replace=True)
                with patch.object(mac, "require_isolated", side_effect=AssertionError):
                    archived = isolation_review.reference(cfg, campaign.name)
                    self.assertEqual(archived["sha256"], gate["sha256"])
                    self.assertEqual(archived["ledger"], gate["ledger"])
                    self.assertNotIn("pass", archived)
                    with self.assertRaisesRegex(Refused, "missing launch journal"):
                        isolation_review.review(cfg, campaign.name)
                atomic(mac.isolation_key(cfg), gate, replace=True)
                next(root.glob("iso-*/4-B/frames/*.png")).unlink()
                with self.assertRaises((Refused, FileNotFoundError)):
                    mac.require_isolated(cfg)
                with self.assertRaises((Refused, FileNotFoundError)):
                    isolation_review.reference(cfg, campaign.name)

    def test_archived_reference_rejects_missing_mixed_or_changed_ledgers(self):
        with tempfile.TemporaryDirectory() as tmp, patch.object(mac, "ROOT", Path(tmp).resolve()):
            run = new_dir(mac.ROOT / "history")
            cfg = config()
            trial = new_dir(run / "life")
            record = dict(run="life", game=cfg["game"], isolation=digest(b"original"))
            append(run / "roster.jsonl", **record)
            atomic(trial / "manifest.json", record)
            with self.assertRaisesRegex(Refused, "ledger"):
                isolation_review.reference(cfg, run.name)
            case = new_dir(mac.ROOT / ("iso-" + uid()))
            atomic(case / "results.jsonl", b"changed")
            with self.assertRaisesRegex(Refused, "ledger"):
                isolation_review.reference(cfg, run.name)
            atomic(trial / "manifest.json", dict(record, isolation="foreign"), replace=True)
            with self.assertRaisesRegex(Refused, "manifest"):
                isolation_review.reference(cfg, run.name)
            append(run / "roster.jsonl", **dict(record, run="life2", isolation="other"))
            with self.assertRaisesRegex(Refused, "isolation"):
                isolation_review.reference(cfg, run.name)
