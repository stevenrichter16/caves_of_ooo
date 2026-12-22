import base64
import io
import json
import plistlib
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from PIL import Image, PngImagePlugin
from player_sim import build_review, local

from player_sim.build import PREFIX, binary, domain_paths, fresh
from player_sim.controls import normalize, tap
from player_sim.local import payload, settings
from player_sim.player import Recorded, Scripted, present
from player_sim.storage import Refused, config, uid


def picture(tag="clean", color="white"):
    f = io.BytesIO()
    m = PngImagePlugin.PngInfo()
    m.add_text("Comment", tag)
    Image.new("RGB", (10, 8), color).save(f, "PNG", pnginfo=m)
    return f.getvalue()


class Boundary(unittest.TestCase):
    def test_scripted_does_not_infer_a_missing_action(self):
        req = present(normalize(picture(), (10, 8)), [])
        script = Scripted([tap("Q")])
        self.assertEqual(script.decide(req).action, tap("Q"))
        with self.assertRaises(Refused):
            script.decide(req)
        with self.assertRaises(Refused):
            Scripted([{"kind": "tap", "keys": ["../../../cmd"]}]).decide(req)

    def test_canary_hidden_causes_and_pixels(self):
        def outgoing(private, color="white"):
            view = normalize(picture(private["path"], color), (10, 8))
            return payload(present(view, [(view, tap("F"))]), settings(1))

        a = outgoing(dict(receipt="private-A", path="LEAK-1", label="Tally", error="stderr"))
        b = outgoing(dict(receipt="private-B", path="LEAK-2", label="Well", error="stdout"))
        self.assertEqual(a, b)
        self.assertNotEqual(a, outgoing(dict(path="LEAK"), "black"))
        for needle in (b"LEAK", b"Tally", b"Well", b"stderr", b"private-A", b"player_sim"):
            self.assertNotIn(needle, a)
        with self.assertRaises(Refused):
            present(b"", [], interest="hidden objective")
        with self.assertRaises(Refused):
            present(b"", [(b"", {"kind": "tap", "keys": ["A"], "path": "LEAK"})])
        with self.assertRaises(Refused):
            normalize(picture(), (11, 8))

    def test_turn_layout_uses_only_the_last_eight_inputs_and_two_frames(self):
        old = normalize(picture("private", color="red"), (10, 8))
        current = normalize(picture("hidden"), (10, 8))
        past = [(old, tap("F"))] * 7 + [(old, tap("LeftShift", "M"))]
        self.assertEqual(present(current, [], layout="turns"), present(current, []))
        req = present(current, past, layout="turns")
        alt = normalize(picture("different hidden cause"), (10, 8))
        same = present(alt, [(b"irrelevant", tap("X"))] + past, layout="turns")
        self.assertEqual(payload(req, settings(1)), payload(same, settings(1)))
        parts = json.loads(payload(req, settings(1)))["messages"]
        self.assertEqual([p["role"] for p in parts], ["user", "assistant", "user"])
        self.assertEqual(
            [base64.b64decode(i) for p in parts for i in p.get("images", [])], [old, current]
        )
        self.assertIn("oldest first: F, F, F, F, F, F, F\n", parts[0]["content"])
        self.assertEqual(json.loads(parts[1]["content"]), past[-1][1])
        self.assertNotIn("images", parts[1])
        self.assertNotIn("irrelevant", str(same))
        for action in (dict(kind="stop", keys=[]), dict(kind="tap", keys=["A"], path="private")):
            with self.assertRaises(Refused):
                present(current, [(old, action)], layout="turns")
        with self.assertRaises(Refused):
            present(current, past, layout="hidden label")

    def test_window_and_recorded_fail_closed(self):
        view = normalize(picture(), (10, 8))
        new = normalize(picture(color="red"), (10, 8))
        past = [(view, tap("E"))] * 8
        req = present(view, [(new, tap("K"))] + past)
        self.assertEqual(req, present(view, past))
        self.assertEqual(len(req.images), 2)
        record = dict(
            request=req.record(), digest=req.fingerprint(), model="stub", usage={}, action=tap("A")
        )
        with patch("socket.socket", side_effect=AssertionError):
            self.assertEqual(Recorded([record]).decide(req).action, tap("A"))
            for replay in (Recorded([]), Recorded([{**record, "digest": "wrong"}])):
                with self.assertRaises(Refused):
                    replay.decide(req)

    def test_compiled_id_and_collisions(self):
        with (
            tempfile.TemporaryDirectory() as d,
            patch("pathlib.Path.home", return_value=Path(d).resolve()),
        ):
            token = "s" + uid()
            bundle, product = PREFIX + token, "PlayerSim" + token
            root, prefs = domain_paths(bundle)
            self.assertEqual(fresh(bundle, product), root)
            for p in (root, prefs):
                p.parent.mkdir(parents=True, exist_ok=True)
                p.touch()
                with self.assertRaises(Refused):
                    fresh(bundle, product)
                p.unlink()
            for invalid in ("com.cavesofooo.playharness", bundle + "/../somewhere", "foo"):
                with self.assertRaises(Refused):
                    domain_paths(invalid)
            app = Path(d).resolve() / "renamed.app"
            (app / "Contents").mkdir(parents=True)
            (app / "Contents/Info.plist").write_bytes(
                plistlib.dumps(dict(CFBundleIdentifier="other"))
            )
            with self.assertRaises(Refused):
                binary(app, bundle, product)

    def test_no_paid_or_remote_backend(self):
        from player_sim.local import endpoint

        with patch("http.client.HTTPConnection", side_effect=AssertionError):
            for cfg in (
                {**config(), "max_cost_usd": 1},
                {**config(), "destination": "https://remote"},
            ):
                with self.assertRaises(Refused):
                    endpoint(cfg, "/api/tags")

    def test_local_provider_rejects_redirects_without_forwarding_images(self):
        with patch("http.client.HTTPConnection") as connections:
            conn = connections.return_value
            response = conn.getresponse.return_value
            response.status = 307
            with self.assertRaisesRegex(Refused, "provider failed"):
                local.endpoint(config(), "/api/chat", b"synthetic")
            connections.assert_called_once_with("127.0.0.1", 19571, timeout=5)
            conn.request.assert_called_once()
            response.read.assert_not_called()
            conn.close.assert_called_once()

    def test_provider_identity_and_tool_response_rejections(self):
        model = dict(name=local.MODEL, digest=local.VERSION, capabilities=["vision"])
        for edit in (dict(name="unapproved"), dict(digest="changed"), dict(capabilities=[])):
            with (
                patch.object(local, "endpoint", return_value={"models": [dict(model, **edit)]}),
                self.assertRaises(Refused),
            ):
                local.verify_local(config())
        result = dict(
            done=True,
            model=local.MODEL,
            message=dict(content=json.dumps(tap("A")), tool_calls=[{}]),
        )
        with (
            patch.object(local, "endpoint", return_value=result) as sent,
            self.assertRaises(Refused),
        ):
            local.LocalVision(config(), settings(2), 5).decide(
                present(normalize(picture(), (10, 8)), [])
            )
        sent.assert_called_once()

    def test_disposable_runtime_scripts_can_only_add_the_supplied_driver(self):
        with tempfile.TemporaryDirectory() as d:
            folder = Path(d).resolve()
            scripts = folder / "Assets/Scripts"
            scripts.mkdir(parents=True)
            code = scripts / "example.cs"
            code.write_text("void Play() {}")
            (scripts / "runtime.asmdef").write_text("example")
            baseline = build_review.scripts(folder)
            self.assertEqual(baseline[0], 2)
            driver = scripts / "SimulatorDriver.cs"
            driver.write_bytes((build_review.build.HELPERS / "SimulatorDriver.cs").read_bytes())
            self.assertEqual(build_review.scripts(folder, True), baseline)
            code.write_text("changed")
            self.assertNotEqual(build_review.scripts(folder, True), baseline)
            driver.write_text("foreign")
            with self.assertRaises(Refused):
                build_review.scripts(folder, True)
            with self.assertRaises(Refused):
                build_review.inspect(
                    {"app": str(folder / "external.app"), "bundle": "outside"}, config(), {}
                )
