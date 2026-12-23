"""Fake Keychain shared by two isolated processes. No live imports or network."""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import json
import time
import webbrowser
from contextlib import ExitStack
from unittest.mock import patch

from campaign2 import account, locks
from player_sim.storage import atomic, canonical, digest, read
from subscription import network, plan, session


def forbidden(*args, **kwargs):
    raise AssertionError("interactive or unexpected path reached")


def start(root, study):
    class Fake:
        def get(self, key):
            return read(root / "vault").get(key)

        def put(self, key, item, *, create=False):
            saved = read(root / "vault")
            assert create == (key not in saved)
            saved[key] = item
            atomic(root / "vault", saved, replace=True)

    calls = []

    def request(route, **kw):
        calls.append(route)
        if route == "exchange":
            assert kw["data"]["refresh_token"] == "EXAMPLE-REFRESH"
            time.sleep(0.08)
            return {
                "access_token": "EXAMPLE-REPLACEMENT",
                "refresh_token": "EXAMPLE-ROTATED",
                "token_type": "bearer",
                "expires_in": 3500,
            }
        assert route == "models" and kw["token"] == read(root / "vault")["account-1"]["access"]
        return {"models": [dict(slug=plan.MODEL, visibility="list")]}

    with ExitStack() as stack:
        for obj, attr in (
            (network.Connection, "generate"),
            (session.Session, "begin"),
            (session.Session, "complete"),
            (session, "host_id"),
            (webbrowser, "open"),
        ):
            stack.enter_context(patch.object(obj, attr, forbidden))
        stack.enter_context(patch.object(network, "request", request))
        # A concurrent starter must fail or wait for a new lease, then reread.
        for i in range(250):
            try:
                stack.enter_context(locks.private(root / "shared"))
                break
            except RuntimeError:
                time.sleep(0.01)
        else:
            raise AssertionError("lost lease")
        host = read(root / "vault")["host"]["id"]
        selected = account.Selected(
            "account-1", digest(canonical([host, "example-1", "example_client"]))
        )
        connection, res = account.preflight(account.Returning(Fake(), selected))
        print(
            json.dumps(
                dict(
                    study=study,
                    calls=calls,
                    result=res,
                    ok=connection.account.binding == selected.binding,
                )
            )
        )


if __name__ == "__main__":
    start(Path(sys.argv[1]), sys.argv[2])
