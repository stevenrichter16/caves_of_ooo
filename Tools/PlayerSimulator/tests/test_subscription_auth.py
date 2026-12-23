import base64
import hashlib
import importlib.util
import io
import json
import os
import time
import unittest
from contextlib import redirect_stderr, redirect_stdout
from unittest.mock import Mock, patch
from urllib.parse import parse_qs, urlsplit

from player_sim.storage import Refused
from subscription import network, plan, session


class Vault:
    def __init__(self):
        self.data = {}

    def put(self, key, data, *, create=False):
        if create != (key not in self.data):
            raise ValueError
        self.data[key] = data

    def get(self, key):
        return self.data.get(key)


def grant(**fields):
    return {
        **dict(
            access_token="example-access-not-live",
            refresh_token="example-refresh",
            id_token="example-id",
            token_type="Bearer",
            scope=session.SCOPE,
            expires_in=3600,
        ),
        **fields,
    }


def connect(account, **fields):
    attempt = account.begin(4555)
    with (
        patch.object(network, "request", return_value=grant(**fields)),
        patch.object(session, "identity", return_value="example-sub"),
    ):
        account.complete(
            attempt, f"/auth/callback?state={attempt.state}&code=c&client_id=oaiapp_dummy"
        )


class OAuth(unittest.TestCase):
    def setUp(self):
        self.vault = Vault()
        self.account = session.Session(self.vault, "account-1")

    def test_initial_and_returning(self):
        a = self.account.begin(4555)
        args = parse_qs(urlsplit(a.url).query)
        self.assertEqual(args["client_id"], ["dynamic_agent_client"])
        self.assertEqual(args["agent_name_hint"], [plan.PLAN["app"]])
        self.assertEqual(args["redirect_uri"], ["http://127.0.0.1:4555/auth/callback"])
        self.assertEqual(
            args["code_challenge"],
            [
                base64.urlsafe_b64encode(hashlib.sha256(a.verifier.encode()).digest())
                .decode()
                .rstrip("=")
            ],
        )
        self.assertNotIn(a.verifier, a.url)
        self.assertIn(session.DIRECT, args["scope"][0])
        path = f"/auth/callback?state={a.state}&code=one&client_id=oaiapp_dummy"
        with (
            patch.object(network, "request", return_value=grant()) as post,
            patch.object(session, "identity", return_value="example-sub") as verify,
        ):
            self.account.complete(a, path)
            verify.assert_called_once_with("example-id", "oaiapp_dummy", a.nonce, refresh=False)
            post.assert_called_once_with(
                "exchange",
                data={
                    "client_id": "oaiapp_dummy",
                    "code": "one",
                    "code_verifier": a.verifier,
                    "grant_type": "authorization_code",
                    "redirect_uri": a.redirect,
                    "resource": session.RESOURCE,
                },
            )
            with self.assertRaises(Refused):
                self.account.complete(a, path)
        same = session.Session(self.vault, "account-1")
        b = same.begin(4333)
        self.assertEqual(b.client, "oaiapp_dummy")
        self.assertEqual(same.binding, self.account.binding)
        self.assertNotEqual(a.state, b.state)
        self.assertNotEqual(a.nonce, b.nonce)
        self.assertNotIn("hint", b.url)
        self.assertNotIn("example-", b.url)
        self.assertIn(self.account.host, parse_qs(urlsplit(b.url).query)["ext_agent_host_id"])
        other = session.Session(self.vault, "account-2")
        self.assertEqual(other.host, same.host)
        self.assertFalse(other.connected)
        with self.assertRaises(Refused):
            b.consume(f"/auth/callback?state={b.state}&code=c&client_id=other1")

    def test_callback_rejections_never_exchange(self):
        for invalid in (
            "?state=bad&code=a&client_id=oaiapp_x",
            "?state=S&code=x&client_id=dynamic_agent_client",
            "?state=S&code=x",
            "?state=S&code=x&state=S&client_id=oaiapp_x",
            "?state=S&error=access_denied&code=x&client_id=oaiapp_x",
            "?state=S&iss=other&code=x&client_id=oaiapp_x",
            "/bad?state=S&code=x&client_id=oaiapp_x",
        ):
            a = self.account.begin(5555)
            with patch.object(network, "request") as sent, self.assertRaises(Refused):
                self.account.complete(a, session.CALLBACK + invalid.replace("S", a.state))
            sent.assert_not_called()
        a = self.account.begin(5555)
        a.until = 0
        with self.assertRaises(Refused):
            a.consume(f"/auth/callback?state={a.state}&client_id=oaiapp_x&code=x")

    def test_no_scope_no_catalog_even_with_api_key(self):
        with self.assertRaisesRegex(network.Halt, "permission"):
            connect(self.account, scope="openid profile email")
        self.assertTrue(self.account.connected)
        self.assertFalse(self.account.enabled)
        self.assertIn("prompt=consent", self.account.begin(3333).url)
        with (
            patch.dict(os.environ, {"OPENAI_API_KEY": "never-use"}),
            patch.object(network, "request") as send,
        ):
            with self.assertRaises(network.Halt):
                network.Connection(self.account).prepare()
            send.assert_not_called()

    def test_account_change_rejected(self):
        connect(self.account)
        original = self.account.binding
        a = self.account.begin(5555)
        with (
            patch.object(network, "request", return_value=grant()),
            patch.object(session, "identity", return_value="other"),
            self.assertRaises(network.Halt),
        ):
            self.account.complete(a, f"/auth/callback?code=x&state={a.state}")
        self.assertEqual(self.account.binding, original)

    def test_expiry_rotates_together(self):
        connect(self.account, expires_in=1)
        new = grant(refresh_token="rotated", access_token="other-example-access")
        for key in ("scope", "id_token"):
            del new[key]
        with patch.object(network, "request", return_value=new) as post:
            self.assertEqual(self.account.access(), "other-example-access")
            post.assert_called_once_with(
                "exchange",
                data={
                    "refresh_token": "example-refresh",
                    "grant_type": "refresh_token",
                    "resource": session.RESOURCE,
                    "client_id": "oaiapp_dummy",
                },
            )
        self.assertEqual(self.vault.data["account-1"]["refresh"], "rotated")
        self.assertEqual(self.vault.data["account-1"]["id"], "example-id")

    def test_ambiguous_refresh_does_not_replay(self):
        connect(self.account, expires_in=1)
        with patch.object(network, "request", side_effect=network.Halt("transport")) as send:
            for _ in range(2):
                with self.assertRaises(network.Halt):
                    session.Session(self.vault, "account-1").access()
        self.assertEqual(send.call_count, 1)

    def test_terminal_auth_and_disconnect(self):
        connect(self.account, expires_in=1)
        with (
            patch.object(network, "request", side_effect=network.Halt("invalid-grant")),
            self.assertRaises(network.Halt),
        ):
            self.account.access()
        self.assertFalse(self.account.connected)
        self.assertEqual(self.account.begin(3333).client, "oaiapp_dummy")
        for error in (None, network.Halt("transport")):
            connect(self.account)
            with (
                patch.object(session, "metadata"),
                patch.object(network, "request", side_effect=error),
            ):
                self.assertEqual(self.account.disconnect(), not error)
            self.assertFalse(self.account.connected)
            self.assertNotIn("example-access", str(self.vault.data))

    @unittest.skipUnless(
        importlib.util.find_spec("jwt"), "install optional subscription environment"
    )
    def test_real_signature_issuer_audience_expiry_nonce(self):
        import jwt
        from cryptography.hazmat.primitives.asymmetric import rsa

        private = rsa.generate_private_key(public_exponent=65537, key_size=2048)
        jwk = json.loads(jwt.algorithms.RSAAlgorithm.to_jwk(private.public_key()))
        jwk.update(kid="local", use="sig", alg="RS256")
        now = int(time.time())
        claims = dict(
            sub="dummy",
            iss=session.ISSUER,
            aud="oaiapp_test",
            nonce="check",
            exp=now + 120,
            iat=now - 10,
        )

        def signed(key=private, **updates):
            return jwt.encode(
                {**claims, **updates}, key, algorithm="RS256", headers={"kid": "local"}
            )

        with patch.object(network, "request", return_value={"keys": [jwk]}):
            self.assertEqual(session.identity(signed(), "oaiapp_test", "check"), "dummy")
            self.assertEqual(
                session.identity(signed(aud=["oaiapp_test"]), "oaiapp_test", "check"), "dummy"
            )
            for token in (
                signed(aud=["oaiapp_test", "other"]),
                signed(iss="bad"),
                signed(aud="wrong"),
                signed(exp=now - 3),
                signed(nonce="bad"),
                signed(sub=""),
                signed(azp="other"),
                signed(key=rsa.generate_private_key(public_exponent=65537, key_size=2048)),
            ):
                with self.assertRaises(network.Halt):
                    session.identity(token, "oaiapp_test", "check")


class Transport(unittest.TestCase):
    def setUp(self):
        self.account = session.Session(Vault(), "account-1")
        self.client = network.Connection(self.account)
        self.req, self.wire = plan.checked(plan.pilot(), "curious", plan.PILOT)
        env = patch.dict(os.environ, {}, clear=True)
        env.start()
        self.addCleanup(env.stop)

    def test_absent_and_hidden_models(self):
        with patch.object(network, "request") as send, self.assertRaises(network.Halt):
            self.client.prepare()
        send.assert_not_called()
        connect(self.account)
        for visibility in ("hidden", "unlisted", None):
            with (
                patch.object(
                    network,
                    "request",
                    return_value={
                        "models": [
                            {"slug": plan.MODEL, "visibility": visibility},
                            {"slug": "terra", "visibility": "list"},
                        ]
                    },
                ),
                self.assertRaisesRegex(network.Halt, "astra-unavailable"),
            ):
                self.client.prepare()

    def test_https_route_no_retry_or_count(self):
        connect(self.account)
        catalog = canonical_bytes({"models": [{"slug": plan.MODEL, "visibility": "list"}]})
        for status, expected in (
            (401, "auth"),
            (403, "permission"),
            (429, "limit"),
            (302, "http"),
            (500, "http"),
            (None, "timeout"),
        ):
            with (
                patch.object(network.http.client, "HTTPSConnection") as new,
                redirect_stdout(io.StringIO()) as out,
                redirect_stderr(io.StringIO()) as err,
            ):
                conn = new.return_value
                bad = (
                    response(status, b'{"error":{"message":"sensitive"}}')
                    if status
                    else TimeoutError("sensitive")
                )
                conn.getresponse.side_effect = [response(200, catalog), bad]
                self.client.discover()
                result = self.client.generate(self.req, self.wire, 1)
                self.assertEqual(result["fault"], expected)
                self.assertEqual(out.getvalue() + err.getvalue(), "")
                self.assertNotIn("sensitive", str(result))
                self.assertEqual(
                    [call.args[:2] for call in conn.request.call_args_list],
                    [("GET", "/v1/models"), ("POST", "/v1/responses")],
                )
                for call in conn.request.call_args_list:
                    self.assertEqual(
                        call.kwargs["headers"]["Authorization"], "Bearer example-access-not-live"
                    )
                self.assertEqual(conn.close.call_count, 2)
        self.assertNotIn("count", network.ROUTES)

    def test_inherited_key_and_wrong_body_withheld(self):
        connect(self.account)
        with patch.object(network.http.client, "HTTPSConnection") as new:
            with (
                patch.dict(os.environ, {"OPENAI_API_KEY": "never-use"}),
                self.assertRaises(Refused),
            ):
                self.client.discover()
            with self.assertRaises(Refused):
                network.request("models", token="sk-example-invalid-no-use")
            with self.assertRaises(Refused):
                self.client.generate(self.req, b"{}", 1)
            new.assert_not_called()

    def test_truncated_and_nonstream_bodies(self):
        for raw, length, mime in (
            (b"short", "50", "text/event-stream"),
            (b"{}", "2", "application/json"),
            (b"{}", "2", "text/event-stream"),
            (b"html", "4", "text/html"),
        ):
            with patch.object(network.http.client, "HTTPSConnection") as new:
                reply = response(200, raw, {"Content-Length": length, "Content-Type": mime})
                new.return_value.getresponse.return_value = reply
                with self.assertRaises(network.Halt):
                    network.request("generate", token="example-access-not-live", data=self.wire)
                new.return_value.request.assert_called_once()

    def test_labels_never_authorize_or_suppress_events(self):
        from test_subscription_stream import completed

        connect(self.account)
        catalog = canonical_bytes({"models": [{"slug": plan.MODEL, "visibility": "list"}]})
        for label, bucket in (
            ("", "absent"),
            ("unknown-private", "other"),
            ("text/event-stream; charset=utf-8", "text/event-stream"),
            ("application/octet-stream", "application/octet-stream"),
        ):
            with patch.object(network.http.client, "HTTPSConnection") as new:

                def reply(body):
                    obj = response(200, body, {"Content-Type": label} if label else {})
                    obj.chunked = True
                    return obj

                valid = b"\xef\xbb\xbf: pulse\n\n" + completed()
                conn = new.return_value
                conn.getresponse.side_effect = [
                    response(200, catalog),
                    reply(valid),
                    reply(valid[:-1]),
                    reply(valid + completed()),
                    reply(b"data: private\n\n"),
                    reply(b'{"error":{"code":"insufficient_quota","message":"private"}}'),
                ]
                self.client.discover()
                result = self.client.generate(self.req, self.wire, 1)
                self.assertEqual(result["action"]["keys"], ["B"])
                self.assertEqual(result["http"]["mime"], bucket)
                self.assertEqual(result["http"]["framing"], "chunked")
                self.assertNotIn("private", str(result))
                for expected in (
                    "unfinished stream",
                    "duplicate or excessive events",
                    "invalid-data",
                    None,
                ):
                    result = self.client.generate(self.req, self.wire, 1)
                    self.assertNotIn("action", result)
                    self.assertNotIn("private", str(result))
                    if expected is None:
                        self.assertEqual(result["fault"], "quota")
                    else:
                        self.assertEqual(result["reason"], expected)
                self.assertEqual(conn.request.call_count, 6)

    def test_real_http_parser_chunking_encoding_and_truncation(self):
        import gzip
        import http.client
        import zlib

        from test_subscription_stream import completed

        connect(self.account)
        wire = plan.provider_cache(self.wire)
        expected = completed(prompt_cache_options={"mode": "implicit"})

        def http_response(body, encoding, *, suffix=b"0\r\n\r\n"):
            payload = (
                b"HTTP/1.1 200 OK\r\nContent-Type: text/event-stream; charset=utf-8\r\n"
                b"Transfer-Encoding: chunked\r\nContent-Encoding: " + encoding + b"\r\n\r\n"
            )
            for chunk in (body[:19], body[19:]):
                payload += f"{len(chunk):x}\r\n".encode() + chunk + b"\r\n"
            sock = Mock()
            sock.makefile.return_value = io.BytesIO(payload + suffix)
            reply = http.client.HTTPResponse(sock)
            reply.begin()
            return reply

        with patch.object(network.http.client, "HTTPSConnection") as new:
            catalog = canonical_bytes({"models": [{"slug": plan.MODEL, "visibility": "list"}]})
            conn = new.return_value
            conn.getresponse.side_effect = [
                response(200, catalog),
                http_response(expected, b"identity"),
                http_response(gzip.compress(expected), b"gzip"),
                http_response(zlib.compress(expected), b"deflate"),
                http_response(expected, b"identity", suffix=b""),
                http_response(gzip.compress(expected)[:-1], b"gzip"),
                http_response(expected, b"unrecognized-private"),
            ]
            self.client.prepare()
            for _ in range(3):
                result = self.client.generate(self.req, wire, 3, provider_cache=True)
                self.assertEqual(result["action"]["keys"], ["B"])
                self.assertEqual(result["cache_mode"], "implicit")
            for phase, reason in (
                ("body", "short-read"),
                ("decoding", "guard"),
                ("decoding", "guard"),
            ):
                rejected = self.client.generate(self.req, wire, 3, provider_cache=True)
                self.assertEqual((rejected["phase"], rejected["reason"]), (phase, reason))
                self.assertNotIn("action", rejected)
                self.assertNotIn("private", str(rejected))
            self.assertEqual(conn.request.call_count, 7)

    def test_client_diagnostics_exclude_messages_and_headers(self):
        import gzip

        from subscription import stream

        with self.assertRaises(Refused):
            network.unpack(gzip.compress(b"a" * (stream.MAX + 1)), "gzip")
        with patch.object(network.http.client, "HTTPSConnection") as api:
            api.return_value.getresponse.side_effect = ConnectionResetError("sensitive-private")
            with self.assertRaises(network.Halt) as ctx:
                network.request("models", token="example-not-real-dummy")
            self.assertEqual(
                ctx.exception.error, {"fault": "transport", "phase": "headers", "reason": "reset"}
            )
            self.assertNotIn("sensitive", str(ctx.exception.error))


def canonical_bytes(value):
    return json.dumps(value).encode()


def response(status, body, headers=None):
    obj = Mock(status=status, chunked=False)
    obj.read.return_value = body
    obj.getheader.side_effect = (headers or {}).get
    return obj
