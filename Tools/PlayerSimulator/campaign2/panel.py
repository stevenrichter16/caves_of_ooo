"""Owner-only foreground control. A return visit never opens a browser."""

import html
import threading
import time
from contextlib import contextmanager

from player_sim.storage import require
from subscription import panel, session
from subscription.network import Halt

from . import plan, store

STOP = "python3 -I -B run_campaign2.py stop --study starter-a"


class Controller(panel.Panel):
    def __init__(self, book):
        super().__init__(book.store, stage=plan.STUDY)
        self.book = book

    def homepage(self):
        s = self.book.summary()
        disabled = store.stopped(self.store.home) or s["closed"]
        profile = html.escape(self.store.selected.label)
        return panel.page(
            "Starter A · " + plan.STUDY,
            f"<p>Selected simulator profile <b>{profile}</b></p>"
            f"<p>Authorized for {s['limit']} subscription requests. Additional credits off by owner confirmation. API spending $0.</p>"
            f"<p>{s['spent']} spent · {s['outstanding']} outstanding · {s['skipped']} skipped · {s['remaining']} remaining</p>"
            + (
                "<strong>Stopped</strong>"
                if disabled
                else panel.form(self.root + "/stop", "Stop study", extra='class="stop"')
            )
            + f"<p>Independent stop command</p><code>{STOP}</code>",
        )

    def submit(self, path, params, port):
        require(path == self.root + "/stop" and not params, "unexpected operation")
        store.stop(self.store.home)
        self.outcome = "user-stop"


@contextmanager
def visible(book):
    controller = Controller(book)
    with panel.Local(("127.0.0.1", 0), panel.Handler) as server:
        server.panel = controller
        url = f"http://127.0.0.1:{server.server_port}{controller.root}"
        print("Local study status and stop", url, flush=True)
        print(STOP, flush=True)
        thread = threading.Thread(
            target=server.serve_forever, kwargs={"poll_interval": 0.1}, daemon=True
        )
        thread.start()
        try:
            yield
        finally:
            server.shutdown()
            thread.join()


class Recovery(panel.Panel):
    """An explicit owner action for an unusable *existing* client only."""

    def __init__(self, book, account):
        super().__init__(book.store)
        self.book = book
        self.account = account

    def homepage(self):
        return panel.page(
            "Renew simulator consent", panel.form(self.root + "/start", "Sign in with ChatGPT")
        )

    def submit(self, path, params, port):
        require(
            path == self.root + "/start" and not params and self.attempt is None,
            "unexpected recovery",
        )
        self.book.check()
        self.account.unchanged()
        session.metadata()
        self.attempt = self.account.begin(port)
        require(session.issued(self.attempt.client), "must retain original client")
        return self.attempt.url

    def callback(self, path):
        self.book.check()
        redirect = super().callback(path)
        self.account.ready()
        self.outcome = "confirmed"
        return redirect


def recover(book, account, cause):
    require(
        not book.attempts
        and cause
        in (
            "renewal-missing",
            "consent-missing",
            "revoked",
            "renewal-uncertain",
            "auth",
            "expired",
        ),
        "interactive authorization not applicable",
    )
    page = Recovery(book, account)
    with panel.opened(page) as server:
        until = time.monotonic() + 600
        while page.outcome is None:
            book.check()
            if time.monotonic() >= until:
                raise Halt("recovery-timeout")
            server.handle_request()
    if page.outcome != "confirmed":
        raise Halt(page.outcome)
