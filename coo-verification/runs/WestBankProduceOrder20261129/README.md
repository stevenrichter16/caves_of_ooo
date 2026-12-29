# Native Morrowfast west-bank produce sale

Run this against an idle Unity Editor with the updated runtime and the ordinary GameBootstrap scene. It uses the same private save isolation and localhost MCP connection as the earlier survey. Override `COO_UNITY_MCP` and `COO_UNITY_INSTANCE` if necessary.

```sh
uv run --with 'mcp==1.26.0' python /Users/steven/coo-verification/runs/WestBankProduceOrder20261129/run.py
```

The harness opens a private copy of the retained TownArrival880 save through the native title. It confirms the two earned hearthbulbs and the seed, walks normally from `(0,22)` to `(21,14)`, and uses `C`, then east, to choose the actual counter’s eight-dram offer. F5 saves before and after the sale. A fresh Continue opens the paid copy and confirms the same post, funded-order state, physical one-unit stock, remainder, seed, and purse. Opening the filled post offers no second sale. The screenshots show the quoted offer, the result, and the filled-order menu after Continue. JSON records are alongside the script and save receipts are under `archives`.

Use `stop` as the last argument to clean up a leftover session owned by this harness. It does not stop a foreign session. An existing run receipt prevents replay from overwriting that evidence.
