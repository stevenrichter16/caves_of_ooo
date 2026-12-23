"""A local consent and stop panel. No third-party assets, request logging or token URLs."""

import html
import secrets
import subprocess
import threading
import time
from contextlib import contextmanager
from http.server import BaseHTTPRequestHandler, HTTPServer
from urllib.parse import urlsplit

from player_sim.storage import require
from sixway.experiment import log

from . import network, session, study
from .network import Halt
from .plan import PLAN, READER

STYLE = """
body {font:17px/1.5 system-ui; margin:4vh auto; max-width:630px; padding:1.2rem; color:#1c2d31}
h1 {font-size:1.8rem; line-height:1.2}
small {color:#48605f}
a {color:#066058}
button,select {font:inherit; padding:.65rem 1rem; border-radius:12px; border:1px solid #a7b5bc}
button,.signin {background:#111; color:white; border:none; cursor:pointer; font-weight:600}
.signin {display:inline-block; text-decoration:none; border-radius:12px; padding:.65rem 1rem}
.stop {background:#991823}
form {margin:1.4rem 0}
label {display:block; margin:1rem 0}
hr {border:none; border-bottom:1px solid #d9dfe2}
"""
HELP = (
    "https://help.openai.com/en/articles/20001542-using-your-chatgpt-plan-in-other-apps-and-sites"
)
MANAGE = (
    '<a href="https://chatgpt.com/settings/usage" target="_blank" rel="noreferrer">Manage usage</a>'
)


def page(title, content):
    return (
        f'<!doctype html><meta charset="utf-8"><meta name="viewport" '
        f'content="width=device-width, initial-scale=1"><title>{PLAN["app"]}</title>'
        f"<style>{STYLE}</style><small>{PLAN['app']} · On this Mac</small>"
        f"<h1>{html.escape(title)}</h1>{content}"
    ).encode()


def form(url, label, content="", *, extra=""):
    return (
        f'<form method="post" action="{url}">{content}'
        f'<button type="submit" {extra}>{label}</button></form>'
    )


class Panel:
    def __init__(self, store, vault=None, *, stage=None):
        self.store, self.vault, self.stage = store, vault, stage
        self.root = "/" + secrets.token_urlsafe(24)
        self.account = self.attempt = self.outcome = None
        self.ready = False

    def homepage(self):
        stopped = study.stopped(self.store.home)
        if stopped:
            return page("Stop recorded", "<p>No further requests or inputs will be started.</p>")
        stop = form(self.root + "/stop", "Stop experiment", extra='class="stop"')
        if self.stage:
            used = sum(e["kind"] == "attempt" for e in self.store.journal("usage").items)
            return page(
                "Using your ChatGPT plan",
                f"<p>{html.escape(self.stage)} · {used} attempts reserved across this study. "
                f"Assigned maximum {READER['cumulative_ceiling']}. Owner limit {READER['owner_attempt_ceiling']}. "
                f"Reload for updated counts. Each request uses the app's shared plan allowance. {MANAGE}</p>"
                f"{stop}<p>Stopping blocks new attempts and inputs. A request or press already sent "
                "cannot be recalled. The game will shut down safely.</p>"
                "<p>Backup stop from Tools/PlayerSimulator</p>"
                "<code>python3 -I -B run_subscription.py stop</code>"
                "<p>This page is active only during this stage. The stop command always works.</p>",
            )
        if self.ready:
            choices = (
                "<p>In <b>ChatGPT → Settings → Usage → App limits → Manage limits</b>, "
                "select this app and save a 10% weekly cap if offered. This shares allowance with "
                "other tools. Check that this app cannot use credits. Do not enable any paid option.</p>"
                '<label><input type="radio" name="limit" value="10" required> '
                "I saved a 10% weekly cap or lower.</label>"
                '<label><input type="radio" name="limit" value="unavailable" required> '
                "No app limit is available and app credits are disabled.</label>"
                '<label><input type="checkbox" name="credits" value="off" required> '
                "I verified this app cannot use additional credits.</label>"
            )
            return page(
                "Confirm your usage controls",
                f"<p>Connected as {self.account.label}. If unsure, leave this step open. "
                f'{MANAGE} · <a href="{HELP}" target="_blank" rel="noreferrer">OpenAI usage help</a>.</p>'
                + form(self.root + "/controls", "Confirm settings", choices)
                + stop,
            )
        bound = log(self.store, "controls")
        options = []
        links = []
        labels = [bound[-1]["label"]] if bound else [f"account-{i}" for i in range(1, 100)]
        for label in labels:
            saved = self.vault.get(label)
            status = (
                "Connect" if not saved else ("Connected" if saved.get("access") else "Reconnect")
            )
            options.append(f'<option value="{label}">{label} · {status}</option>')
            links.append(
                f"<p><small>{label} · {status}</small><br>"
                f'<a data-oai-siwc-button class="signin" href="{self.root}/start?account={label}">'
                "Continue with ChatGPT</a></p>"
            )
            if not saved:
                break
        picker = (
            '<label>Local ChatGPT account <select name="account">'
            + "".join(options)
            + "</select></label>"
        )
        return page(
            "Connect the simulator",
            "<p>This independent personal project will ask OpenAI for your basic account identity "
            "and permission to use your ChatGPT plan. Use your own eligible account. "
            "Astra will receive game images, recent inputs and a fixed prompt for each choice. "
            "Your ChatGPT conversations and Codex credentials are never read.</p>"
            f"<p>The study ends at {READER['cumulative_ceiling']} attempts or earlier, including synthetic checks, fixed screens "
            "and two isolated lives. Usage may reduce allowance available to Codex. No API keys "
            "or additional credits. Sign-in alone starts no inference.</p>"
            + "".join(links)
            + "<hr><h2>Privacy and control</h2><p>OpenAI handles sign-in and model requests. "
            "The app verifies the account and keeps the registration, identity and tokens in this "
            "Mac’s Keychain. Only local evidence is retained for review. No analytics. "
            "Disconnect below or in ChatGPT Settings. Local disconnect clears tokens and keeps "
            "the registration for later sign-in. A local stop button is available during each run. "
            f'<a href="{HELP}" target="_blank" rel="noreferrer">Learn about plan usage</a>.</p>'
            + form(self.root + "/disconnect", "Disconnect selected account", picker)
            + stop,
        )

    def submit(self, path, params, port):
        if path == self.root + "/stop":
            study.stop(self.store.home)
            self.outcome = "user-stop"
            return None
        require(not self.stage and self.outcome is None, "invalid control")
        self.store.running()
        if path == self.root + "/controls":
            require(
                self.ready
                and params.get("credits") == "off"
                and params.get("limit") in ("10", "unavailable"),
                "missing confirmation",
            )
            self.store.bind(self.account, params["limit"])
            self.outcome = "confirmed"
            return None
        require(
            path in (self.root + "/start", self.root + "/disconnect")
            and self.attempt is None
            and not self.ready,
            "unexpected request",
        )
        bindings = log(self.store, "controls")
        require(not bindings or bindings[-1]["label"] == params["account"], "locked account")
        account = session.Session(self.vault, params["account"])
        if path == self.root + "/disconnect":
            self.outcome = "disconnected" if account.disconnect() else "local-only"
            return None
        session.metadata()
        self.account = account
        self.attempt = account.begin(port)
        return self.attempt.url

    def callback(self, path):
        require(not self.stage and self.attempt is not None and not self.ready, "no pending flow")
        self.store.running()
        self.account.complete(self.attempt, path)
        self.attempt = None
        self.ready = True
        return self.root


class Local(HTTPServer):
    def handle_error(self, request, client_address):
        pass  # never expose a callback, URL or credential

    def get_request(self):
        sock, addr = super().get_request()
        sock.settimeout(3)
        return sock, addr


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def reply(self, body, *, status=200, location=None):
        self.send_response_only(status)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.send_header(
            "Referrer-Policy",
            "same-origin" if self.path == self.server.panel.root else "no-referrer",
        )
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header(
            "Content-Security-Policy",
            "default-src 'none'; style-src 'unsafe-inline'; "
            "form-action 'self' https://auth.openai.com; frame-ancestors 'none'; base-uri 'none'",
        )
        if location:
            self.send_header("Location", location)
        self.end_headers()
        self.wfile.write(body)

    def route(self):
        panel = self.server.panel
        port = self.server.server_port
        host = f"127.0.0.1:{port}"
        if (
            self.client_address[0] != "127.0.0.1"
            or self.headers.get_all("Host") != [host]
            or len(self.path) > 8192
        ):
            return self.reply(b"", status=400)
        try:
            if self.command == "GET":
                if self.path == panel.root:
                    return self.reply(panel.homepage())
                current = urlsplit(self.path)
                if current.path == panel.root + "/start" and not panel.stage:
                    if self.headers.get("Sec-Fetch-Site") not in (None, "same-origin"):
                        return self.reply(b"", status=403)
                    if panel.attempt is not None:
                        return self.reply(
                            page(
                                "Sign-in in progress",
                                "<p>Finish in your open OpenAI sign-in window.</p>",
                            )
                        )
                    redirect = panel.submit(current.path, session.params(current.query), port)
                    print("Browser authorization initiated.", flush=True)
                    return self.reply(b"", status=303, location=redirect)
                if urlsplit(self.path).path == session.CALLBACK and not panel.stage:
                    print("Received browser callback.", flush=True)
                    return self.reply(b"", status=303, location=panel.callback(self.path))
                return self.reply(b"", status=404)
            if (
                self.headers.get_all("Origin") != ["http://" + host]
                or self.headers.get_content_type() != "application/x-www-form-urlencoded"
                or self.headers.get("Transfer-Encoding")
                or not self.path.startswith(panel.root + "/")
            ):
                return self.reply(
                    page("Form blocked", "Please return to the local page and try again."),
                    status=403,
                )
            size = int(self.headers["Content-Length"])
            require(0 <= size <= 256, "form too large")
            data = session.params(self.rfile.read(size).decode("ascii"))
            redirect = panel.submit(self.path, data, port)
            if redirect:
                return self.reply(b"", status=303, location=redirect)
            title = {
                "confirmed": "Settings confirmed. You can close this tab.",
                "disconnected": "Local tokens cleared.",
                "local-only": "Local tokens cleared. Confirm remote disconnect in ChatGPT Settings.",
                "user-stop": "Stop recorded. No new requests.",
            }[panel.outcome]
            return self.reply(page(title, ""))
        except Exception as error:
            if not panel.stage:
                category = error.category if isinstance(error, Halt) else "sign-in-failed"
                if category == "sign-in-failed":
                    import traceback

                    tb = traceback.extract_tb(error.__traceback__)
                    where = [
                        frame.lineno
                        for frame in tb
                        if frame.filename.endswith(("/session.py", "/panel.py"))
                    ]
                    # Only local source line numbers. Never print exception strings or URL parameters.
                    print("Local check failed", type(error).__name__, where, flush=True)
                if category in ("callback-state", "callback-parameters"):
                    print("Ignored unsolicited callback", category, flush=True)
                else:
                    panel.outcome = category
            return self.reply(
                page(
                    "Request withheld",
                    "<p>No credentials are needed in chat. "
                    "Return to the simulator for next steps.</p>",
                ),
                status=400,
            )

    do_GET = do_POST = route


@contextmanager
def opened(panel):
    with Local(("127.0.0.1", 0), Handler) as server:
        server.panel = panel
        server.timeout = 0.5
        url = f"http://127.0.0.1:{server.server_port}{panel.root}"
        subprocess.run(
            ["/usr/bin/open", *(["-g"] if panel.stage else []), url],
            stdin=subprocess.DEVNULL,
            stdout=subprocess.DEVNULL,
            stderr=subprocess.DEVNULL,
            check=True,
            timeout=10,
        )
        yield server


def connect(store, vault):
    panel = Panel(store, vault)
    with opened(panel) as server:
        print("Waiting for browser sign-in and usage settings. No inference.", flush=True)
        end = time.monotonic() + 3600
        while panel.outcome is None:
            store.running()
            if time.monotonic() >= end:
                raise Halt("panel-expired")
            server.handle_request()
    if panel.outcome == "confirmed":
        store.authorized(panel.account)
        print("Owner controls confirmed. Checking model visibility.", flush=True)
        model = network.Connection(panel.account).discover()
        print("Visible model", model)
        store.journal("assignments").write("catalog", model=model)
    elif panel.outcome in ("disconnected", "local-only"):
        print(panel.outcome)
    else:
        raise Halt(panel.outcome)


@contextmanager
def stop_panel(store, stage):
    panel = Panel(store, stage=stage)
    with opened(panel) as server:
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            store.running()
            yield
        finally:
            server.shutdown()
            thread.join()
