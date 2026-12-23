"""Separate affirmative operations only. No default model or command."""

import sys

from player_sim.storage import require
from sixway.experiment import log

from . import plan, study


def run(args):
    if args == ["stop"]:
        study.stop()
        print("Stop recorded. Pending operations cannot be recalled.")
        return 0
    if args not in (["enroll"], ["connect"], ["catalog"], ["disconnect"]):
        print(
            "Usage: python3 -I -B run_subscription.py parity|enroll|connect|catalog|stop|disconnect"
        )
        return 2
    require(sys.platform == "darwin", "recording Mac required")
    plan.preflight()
    if args == ["enroll"]:
        study.enroll()
        return 0
    from . import network, panel, session
    from .keychain import Keychain

    with study.local() as store:
        vault = Keychain()
        if args == ["connect"]:
            store.running()
            require(not store.journal("usage").items, "study already started")
            panel.connect(store, vault)
            return 0
        controls = log(store, "controls")
        if not controls:
            raise network.Halt("check-controls")
        account = session.Session(vault, controls[-1]["label"])
        if args == ["disconnect"]:
            if account.disconnect():
                print("Disconnected. Registration retained.")
            else:
                print("Local tokens cleared. Confirm remote revocation in ChatGPT Settings.")
            return 0
        store.authorized(account)
        model = network.Connection(account).discover()
        print("Visible model", model)
    return 0
