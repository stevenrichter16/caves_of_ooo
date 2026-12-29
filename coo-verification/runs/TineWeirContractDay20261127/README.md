# Tine weir contract native tools

This directory contains private operator helpers. It has not launched Unity or sent inputs.

1. Before starting, save the output of `python3 native.py final-environment.cs` and run `python3 guard-files.py` to pin the normal Quick files and foreign tracked edits.
2. `python3 native.py start.cs | tee start-receipt.json` enters Play in a disposable save root. Check `runtime-ready.cs`, then run `prepare-new.cs` before using the ordinary N title choice. Start pins seed 2 before GameBootstrap in the established editor mode. The preparation check verifies the generated seed before the key. Choose the normal starting build.
3. Optional inputs use the copied native keyboard adapters. Run `focus.cs`, `setup.cs`, and if necessary `input-playtest.cs` before using `key.py`. At surface, Shift+Comma enters the atlas. From Gleaners, N,N,E,N,E reaches Tine. Shift+Period enters Tine.
4. `python3 native.py snapshot.cs` reads the exact owner, global and settlement clocks, saved concern, purse, weir, conditions, stock and local coordinates. It can inspect already cached Tine during an away branch. It creates neither a settlement nor merchandise.
5. After native F5 and save completion, `python3 archive.py Pending start-receipt.json` preserves a copy under `archives/Pending` with hashes. `python3 native.py stop.cs` restores the owned input/seed/scenario state and delegates save root, last-game preference and presentation cleanup to NativeSaveIsolation.
6. To fork, `python3 fork.py Pending | tee fork-receipt.json` copies the pinned files to a new isolated root. The operator chooses native C Continue. Use the new receipt for later archive operations. Recheck `final-environment.cs` after shutdown and use `python3 guard-files.py after` to compare the pinned originals.

No operation here edits repository sources or normal save files. The virtual keyboard is used only when the owning operator explicitly invokes it.
