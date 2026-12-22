# Player simulator

Campaign 1 is in development. See [handoff](HANDOFF.md), [full brief](Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md), [acceptance ledger](Docs/Phase-Ledger.md) and [decisions](Docs/Architecture-Decisions.md).

From Tools/PlayerSimulator, use Python 3.12 and a private environment.

```sh
python3 -m venv .venv
source .venv/bin/activate
python3 -m pip install -r requirements.txt
python3 -m unittest discover -s tests
```

No live play is permitted before the isolation check passes.
