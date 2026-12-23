"""Fixed-route HTTPS only. One request, no proxies, redirects or automatic retries."""

import http.client
import os
import signal
import ssl
import time
from contextlib import contextmanager
from urllib.parse import urlencode

from player_sim.storage import Refused, canonical, require

from . import stream
from .plan import LIMITS, MODEL

AUTH = "auth.openai.com"
API = "api.openai.com"
ROUTES = {
    "discovery": (AUTH, "GET", "/.well-known/openid-configuration"),
    "keys": (AUTH, "GET", "/.well-known/jwks.json"),
    "exchange": (AUTH, "POST", "/api/accounts/oauth/token"),
    "revoke": (AUTH, "POST", "/api/accounts/oauth/revoke"),
    "models": (API, "GET", "/v1/models"),
    "generate": (API, "POST", "/v1/responses"),
}


class Halt(Refused):
    """Controlled local categories only, never interpolate a remote exception."""

    def __init__(self, category, *, error=None):
        super().__init__(category)
        self.category = category
        self.error = error or {"fault": category}


@contextmanager
def deadline(seconds):
    """Wall deadline including DNS, TLS and slow-drip bodies. CLI main thread only."""

    def timeout(*_):
        raise TimeoutError

    require(
        0 < seconds <= LIMITS["operation_seconds"]
        and not any(signal.getitimer(signal.ITIMER_REAL)),
        "timer conflict",
    )
    before = signal.signal(signal.SIGALRM, timeout)
    try:
        signal.setitimer(signal.ITIMER_REAL, seconds)
        yield
    finally:
        signal.setitimer(signal.ITIMER_REAL, 0)
        signal.signal(signal.SIGALRM, before)


def request(route, *, token=None, data=None, seconds=25):
    host, method, path = ROUTES[route]
    require("OPENAI_API_KEY" not in os.environ, "unexpected external billing configuration")
    require((data is not None) == (method == "POST"), "request shape")
    headers = {
        "Accept": "text/event-stream" if route == "generate" else "application/json",
        "Accept-Encoding": "identity",
    }
    if host == API:
        require(
            type(token) is str
            and token.isascii()
            and token.isprintable()
            and len(token) >= 16
            and not token.startswith("sk-")
            and " " not in token,
            "missing plan credential",
        )
        headers["Authorization"] = "Bearer " + token
        if data is not None:
            require(type(data) is bytes and token.encode() not in data, "unsafe body")
            headers["Content-Type"] = "application/json"
    else:
        require(token is None, "wrong destination")
        if data is not None:
            headers["Content-Type"] = "application/x-www-form-urlencoded"
            data = urlencode(data).encode("ascii")
    conn = None
    try:
        with deadline(seconds):
            conn = http.client.HTTPSConnection(
                host, 443, timeout=seconds, context=ssl.create_default_context()
            )
            conn.set_debuglevel(0)
            conn.request(method, path, body=data, headers=headers)
            reply = conn.getresponse()
            declared = reply.getheader("Content-Length")
            require(not (declared and reply.chunked), "ambiguous length")
            require(
                reply.getheader("Content-Encoding", "identity").lower() == "identity",
                "unexpected encoding",
            )
            raw = reply.read(stream.MAX + 1)
            require(
                len(raw) <= stream.MAX and (declared is None or int(declared) == len(raw)),
                "invalid response length",
            )
            require(not token or token.encode() not in raw, "sensitive response")
            if reply.status != 200:
                try:
                    detail = stream.decode(raw)
                except (ValueError, TypeError, RecursionError, Refused):
                    detail = {}
                error = stream.failure(reply.status, detail)
                raise Halt(error["fault"], error=error)
            if route == "generate":
                require(
                    reply.getheader("Content-Type", "").split(";")[0].strip().lower()
                    == "text/event-stream",
                    "not SSE",
                )
                return raw
            if route == "revoke":
                require(not raw, "revocation unconfirmed")
                return None
            return stream.decode(raw)
    except Halt:
        raise
    except TimeoutError:
        raise Halt("timeout") from None
    except Exception:
        raise Halt("transport") from None
    finally:
        if conn is not None:
            conn.close()


class Connection:
    """Construct only from the validated account. Re-discover after each refresh."""

    def __init__(self, session):
        self._session = session
        self._visible_until = 0

    @property
    def account(self):
        return self._session

    def discover(self):
        token = self._session.access()
        catalog = request("models", token=token)
        models = catalog.get("models")
        if type(models) is not list or not any(
            type(item) is dict and item.get("slug") == MODEL and item.get("visibility") == "list"
            for item in models
        ):
            raise Halt("astra-unavailable")
        self._visible_until = min(self._session.expiry - 120, time.time() + 900)
        self._visible_generation = self._session.generation
        return MODEL

    def prepare(self):
        if (
            time.time() >= self._visible_until
            or self._session.generation != self._visible_generation
        ):
            self.discover()

    def generate(self, req, wire, seconds, *, provider_cache=False):
        from . import plan

        expected = plan.encode(req)
        if provider_cache:
            expected = plan.provider_cache(expected)
        require(self._visible_until > time.time() and wire == expected, "unchecked generation")
        # No refresh after reservation and no token different from the catalog's connection.
        token = self._session.access(refresh=False)
        require(self._session.generation == self._visible_generation, "changed connection")
        try:
            raw = request("generate", token=token, data=wire, seconds=seconds)
            result = stream.parse(req, raw, provider_cache=provider_cache)
            if token.encode() in canonical(result):
                return {"fault": "sensitive"}
            return result
        except Halt as exc:
            return exc.error
