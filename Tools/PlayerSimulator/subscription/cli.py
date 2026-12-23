"""Separate affirmative operations only. No default model or command."""

import sys

from player_sim.storage import require
from sixway.experiment import log

from . import plan, study


def authorized(store):
    from . import network, session
    from .keychain import Keychain

    controls = log(store, "controls")
    if not controls:
        raise network.Halt("check-controls")
    account = session.Session(Keychain(), controls[-1]["label"])
    store.authorized(account)
    return network.Connection(account)


def run(args):
    if args == ["stop"]:
        study.stop()
        print("Stop recorded. Pending operations cannot be recalled.")
        return 0
    stages = ("pilot", "silent", "question")
    if len(args) == 2 and args[1] == "--use-plan" and args[0] in stages:
        from . import panel
        from . import stages as blocks
        from .runtime.budget import Ledger

        require(sys.platform == "darwin", "recording Mac required")
        with study.locked() as (store, old):
            Ledger(store).ready()
            space = study.Capacity(store)
            cloud = authorized(store)
            with panel.stop_panel(store, args[0]):
                blocks.run(store, old, space, cloud, args[0])
        return 0
    if args == ["status"]:
        from .runtime.budget import Ledger

        with study.inspect() as (store, _):
            print(Ledger(store).summary())
            print(
                "Sealed",
                [
                    r["kind"]
                    for r in store.journal("assignments").items
                    if r["kind"].endswith("-sealed")
                ],
                "stop",
                study.stopped(store.home),
            )
        return 0
    if args not in (["enroll"], ["connect"], ["catalog"], ["disconnect"]):
        print(
            "Usage: python3 -I -B run_subscription.py parity|enroll|connect|catalog|stop|disconnect|status or pilot|silent|question --use-plan"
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
