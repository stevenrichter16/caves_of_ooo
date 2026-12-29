# Native Gleaners grit-stop replay

This is an unexecuted harness for the updated Unity Editor runtime on the existing GameBootstrap scene. Leave the scene clean and the Editor out of Play Mode. The default MCP connection is the same localhost endpoint and editor instance used by the earlier footing replay. Override `COO_UNITY_MCP` and `COO_UNITY_INSTANCE` if needed.

```sh
uv run --with mcp python /Users/steven/coo-verification/runs/PorterGritStop20261129/run.py all
```

Run `control`, `authorized`, or `dry` separately to narrow the comparison. The `stop` argument asks only this run's own save isolation to stop and restore editor/input settings. Replay refuses to overwrite the same branch's evidence.

Every branch opens a private copy of the pinned, earned seed-65 carrying save through the real title Continue. Preparation moves the loaded porter one legal cell east from `(27,20)` to `(28,20)`, within reach of the actual marker at `(29,19)`. All comparisons use the same preparation. The porter can step west onto its original square to rejoin the earned route. The harness supplies one real coarse grit and leaves a 40-turn oil film on that west step for the two slippery branches. If the film still leaves an ordinary detour, it blocks only the first usable exit of that detour, with identical controls in the dry branch. The fixture receipt records all controls. Staging checks that one grit application is sufficient to unlock the remainder. The shipment, player position and game clock stay as earned. All actions following preparation use normal player input and NPC turns. `C` and the naturally reachable direction open the marker menu, and arrows and Return choose the visible action. Period advances the normal game and F5 saves.

- The control keeps the grit in the player's pack while the loaded porter pauses on the first wait.
- The authorized branch logs the highlighted marker action, confirms it is free, and archives the physical dose in the marker at tick 1060. A fresh Continue restores that exact dose and authorization. On the next wait the porter remains in place, spends the dose and treats the original slick. A second fresh Continue preserves the used state and the porter steps across on the next wait. The same parcel and clay reach the same shelf and the original fare settles once.
- The dry branch authorizes the same dose, walks through normally, and delivers while the exact unused grit remains at the marker.

Screenshots land in `screens`. JSON records include menu rows, positions, the player log, exact lot and shelf contents, named authorization, physical stock, footing, purses and escrow. F5 archives use exact four-file hashes whenever both backup files are present. The source archive and editor environment are compared before and after each branch. All starting and output saves are private verification files.
