from dataclasses import replace
import io, json, os
from unittest.mock import patch
from PIL import Image
from PIL.PngImagePlugin import PngInfo

from player_sim import player, local
from player_sim.controls import tap
from player_sim.origins import Public
from player_sim.storage import Refused, new_dir
from sixway import provider
from sixway.budget import Ledger
from sixway.design import Draw, PROVIDERS, REVISED, request, pairs, static_order, life_draw
from sixway.space import Capacity
from test_six_budget import Stores


def scene(hidden=False):
    def png(color):
        out = io.BytesIO()
        tags = PngInfo()
        if hidden:
            tags.add_text("Invisible", "leak")
        Image.new("RGB", (1024, 640), color).save(out, "PNG", pnginfo=tags)
        return out.getvalue()

    return Public(png("red"), png("blue"), (tap("C"),))


def response(model="T", action=None):
    return dict(
        status="completed",
        model=PROVIDERS[model],
        service_tier="default",
        store=False,
        max_output_tokens=1024,
        usage=dict(
            input_tokens=3100,
            output_tokens=80,
            total_tokens=3180,
            input_tokens_details=dict(cached_tokens=0),
            output_tokens_details=dict(reasoning_tokens=61),
        ),
        output=[
            dict(
                type="message",
                role="assistant",
                content=[dict(type="output_text", text=json.dumps(action or tap("LeftCtrl", "M")))],
            )
        ],
    )


def fake(op, *args):
    if op == "count":
        return dict(object="response.input_tokens", input_tokens=3100)
    return response()


class Protocol(Stores):
    def test_refresh_is_literal_and_never_falls_back(self):
        from run_six import refresh

        key = "sk-" + "fake-sentinel"
        valid = 'export OPENAI_API_KEY="' + key + '"\n'
        self.assertEqual(refresh(["ignore=other\n", valid]), key)
        for case in (
            [],
            [valid, valid],
            ["export OPENAI_API_KEY=$(something)"],
            [valid, "OPENAI_API_KEY=$other"],
            ["# " + valid],
            [valid.strip() + "; command"],
        ):
            self.assertIsNone(refresh(case))

    @classmethod
    def setUpClass(cls):
        cls.d = Draw("silent", "s02", "C", 1, 0, 19412)
        cls.public = scene()

    def test_independent_settings_and_schedule(self):
        draws = static_order()
        self.assertEqual(len({d.key for d in draws}), 129)
        for p in PROVIDERS:
            self.assertEqual(sum(d.provider == p for d in draws), 43)
        self.assertEqual(pairs()[0], pairs()[3][::-1])
        self.assertEqual(len({life_draw(i, n).key for i in range(8) for n in range(1, 81)}), 640)
        for profile in ("curious", "livelihood"):
            old = request(self.public, profile, self.d)
            new = request(self.public, profile, replace(self.d, arm="D"))
            self.assertEqual(old.text.replace(player.PROMPT, REVISED), new.text)
            self.assertEqual(old.images, new.images)
            self.assertEqual(old.schema, new.schema)
            self.assertEqual(old.text.splitlines()[-2], "Your recent inputs, oldest first: C")
            for d in draws:
                if d.stage == "question" and d.provider == "T":
                    q = request(self.public, profile, d)
                    self.assertNotIn(REVISED, q.text)
                    self.assertNotIn(player.PROMPT, q.text)
                    self.assertNotIn(player.CONTRACT, q.text)
                    if d.case == "s11":
                        self.assertEqual(q, player.disposable(old, "change"))

    def test_default_fast_project_is_overridden_and_counts_are_bounded(self):
        r = request(self.public, "curious", self.d)
        a, b = [json.loads(provider.encode(r, self.d, o)) for o in ("count", "generate")]
        self.assertEqual(a, {k: b[k] for k in ("model", "input", "reasoning", "text")})
        self.assertEqual(b["service_tier"], "default")
        self.assertEqual(b["prompt_cache_options"], {"mode": "explicit"})
        self.assertFalse(b["store"])
        self.assertEqual(b["max_output_tokens"], 1024)
        self.assertNotIn("tools", b)
        self.assertNotIn(self.d.key, json.dumps(b))
        no_echo = response()
        del no_echo["store"]
        self.assertEqual(provider.costs("T", "generate", no_echo, 3100), (3500000, 0))
        self.assertEqual(
            [p.get("detail") for p in a["input"][0]["content"]], [None, "original", "original"]
        )
        for variant in (
            {"service_tier": "fast"},
            {"model": "wrong"},
            {"usage": None},
            {"store": True},
            {"store": None},
            {"max_output_tokens": 2048},
        ):
            bad = {**response(), **variant}
            self.assertEqual(
                provider.record(r, self.d, "generate", b"", bad, 1, 3100)["error"], "accounting"
            )
        with self.assertRaises(Refused):
            request(scene(True), "curious", self.d)
        with self.assertRaises(Refused):
            request(self.public, "curious\nanswer", self.d)

    def test_credential_isolation_and_failures(self):
        secret = "never-print-test-credential"
        r = request(self.public, "curious", self.d)
        b = provider.encode(r, self.d, "count")
        with patch.dict(
            os.environ, OPENAI_API_KEY=secret, HTTPS_PROXY=secret, SSLKEYLOGFILE=secret
        ):
            s = os.environ.pop("OPENAI_API_KEY")
            provider.clean_environment()
            self.assertNotIn(secret, str(dict(os.environ)))
            with self.assertRaises(Refused):
                provider.Cloud(None, True)
            with self.assertRaises(Refused):
                provider.Cloud(s, False)
            cloud = provider.Cloud(s, True)
            with patch("sixway.provider.preflight"), patch("http.client.HTTPSConnection") as client:
                for op, body in (
                    ("http://other", b),
                    ("count", b + secret.encode()),
                    ("count", b + b"x"),
                ):
                    with self.assertRaises(Refused):
                        cloud(op, body, 1, self.public, "curious", self.d)
                self.assertFalse(client.called)
                for code in (301, 307, 400, 401, 403, 404, 429, 500, 200):
                    resp = client.return_value.getresponse.return_value
                    resp.status = code
                    resp.read.return_value = secret.encode()
                    result = cloud("count", b, 1, self.public, "curious", self.d)
                    self.assertIn("fault", result)
                    self.assertNotIn(secret, str(result))
                    self.assertEqual(client.call_args.args[:2], ("api.openai.com", 443))
                    self.assertEqual(
                        client.return_value.request.call_args.args,
                        ("POST", "/v1/responses/input_tokens"),
                    )
                self.assertEqual(client.call_count, 9)
                for reason, want in [
                    ("credit_balance_exhausted", "quota"),
                    ("insufficient_quota", "quota"),
                    ("slow_down", "throttle"),
                    (secret, None),
                ]:
                    resp.status = 429
                    resp.read.return_value = json.dumps(
                        dict(error=dict(message=secret, code=reason))
                    ).encode()
                    result = cloud("count", b, 1, self.public, "curious", self.d)
                    self.assertEqual(result.get("category"), want)
                    self.assertNotIn(secret, str(result))
                client.return_value.request.side_effect = ValueError(secret)
                self.assertEqual(
                    cloud("count", b, 1, self.public, "curious", self.d), {"fault": "transport"}
                )

    def test_exact_draw_identity_and_crash(self):
        with self.lock(True) as s:
            new_dir(s.home / "requests")
            ledger = Ledger(s)
            ledger.fund("block", 100000000)
            runner = provider.Runner(ledger, Capacity(s), cloud=fake)
            for i in (1, 2):
                d = replace(self.d, rep=i)
                runner.dispatch(self.public, "curious", d, "count", "block", 4096)
                row = runner.dispatch(self.public, "curious", d, "generate", "block", 3100)
                self.assertEqual(row["action"], tap("LeftCtrl", "M"))
                self.assertEqual(row["paid"], 3500000)
            first = row["wire"]
        with self.lock() as s:
            ledger = Ledger(s)
            runner = provider.Runner(ledger, Capacity(s), cloud=fake)
            for i in (1, 2):
                d = replace(self.d, rep=i)
                row = provider.replay_operation(
                    s.home, ledger.account, self.public, "curious", d, "generate"
                )
                self.assertEqual(row["wire"], first)
                with self.assertRaises(Refused):
                    runner.dispatch(self.public, "curious", d, "generate", "block", 3100)
            d = replace(self.d, rep=3)
            runner.dispatch(self.public, "curious", d, "count", "block", 4096)
            with (
                self.assertRaises(KeyboardInterrupt),
                patch.object(ledger, "receipt", side_effect=KeyboardInterrupt),
            ):
                runner.dispatch(self.public, "curious", d, "generate", "block", 3100)
        with self.lock() as s:
            ledger = Ledger(s)
            self.assertEqual(ledger.account.summary()["uncertain"], 8220000)
            with self.assertRaises(Refused):
                provider.Runner(ledger, Capacity(s), cloud=fake).dispatch(
                    self.public, "curious", d, "generate", "block", 3100
                )

    def test_local_offline_replay(self):
        with self.lock(True) as s:
            new_dir(s.home / "requests")
            ledger = Ledger(s)
            ledger.fund("q", 0)

            def sender(body, timeout):
                self.assertEqual(json.loads(body)["model"], local.MODEL)
                return dict(
                    model=local.MODEL,
                    done=True,
                    done_reason="stop",
                    prompt_eval_count=2100,
                    eval_count=12,
                    message=dict(content=json.dumps(tap("C"))),
                )

            runner = provider.Runner(ledger, Capacity(s), local_send=sender)
            d = replace(self.d, arm="B")
            row = runner.dispatch(self.public, "curious", d, "generate", "q", 8192)
            self.assertEqual(row["action"], tap("C"))
            self.assertEqual(
                provider.replay_operation(
                    s.home, ledger.account, self.public, "curious", d, "generate"
                ),
                row,
            )

    def test_chords_refusal_and_truncation(self):
        req = request(self.public, "curious", self.d)
        for a in (
            tap("W"),
            tap("LeftShift", "C"),
            dict(kind="stop", keys=[]),
            dict(kind="pause", keys=[]),
        ):
            self.assertEqual(provider.parse(req, response(action=a), "T", 1), (a, None))
        for a in ({"kind": "tap", "keys": ["C", "C"]}, {"kind": "tap", "keys": []}):
            self.assertEqual(provider.parse(req, response(action=a), "T", 1), (None, "invalid"))
        self.assertEqual(
            provider.parse(req, dict(response(), status="incomplete"), "T", 1), (None, "incomplete")
        )
        raw = response()
        raw["output"][0]["content"][0]["type"] = "refusal"
        self.assertEqual(provider.parse(req, raw, "T", 1), (None, "refused"))
