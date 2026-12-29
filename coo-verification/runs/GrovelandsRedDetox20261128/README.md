# Grovelands red growth to mending tonic

The private fork uses the earned seed-65 Fen save at `Overworld.0.8.0`, local `(40,12)`, tick 4020, 38/40 HP. The original save paths and SHA-256 hashes are in [source-pin.json](source-pin.json). All observations and archives go under this run directory.

## Resume in the normal client

Run these stages in order once the target Editor is idle and clean. Reuse the prior Lampwell MCP-capable Python interpreter. The commands below specify the cached MCP package. The plain shell Python has no MCP module.

```sh
cd /Users/steven/coo-verification/runs/GrovelandsRedDetox20261128
uv run --no-project --offline --with mcp python start-private.py
uv run --no-project --offline --with mcp python harvest-fen.py
uv run --no-project --offline --with mcp python reach-sill.py
uv run --no-project --offline --with mcp python detox-brew.py --raw-preview
uv run --no-project --offline --with mcp python stop-private.py completed-stop
uv run --no-project --offline --with mcp python start-private.py fork-cleansed
uv run --no-project --offline --with mcp python check-fresh.py
uv run --no-project --offline --with mcp python stop-private.py continue-stop
```

- The fork brings up the normal title menu and sends Continue. The harvest script walks Down three times, opens Interact east, and selects Harvest on original red growth 51714 at `(41,15)`. It expects two GroveRed and the source gone. F5 preserves the earned output in `archives/FenHarvest`.
- World travel uses Shift+Comma, ten east plus two south, and Shift+Period. This atlas leg is scripted from the saved coordinates and awaits a native check. On arrival, the script uses the existing cell map to reach clear grass just south of Sill still 7412 at `(41,12)`. If interrupted, check the newest receipt and resume with ordinary movement. The still is required for detox; a single subsequent brew can be mixed from the pack.
- In the pack, Tab reaches Crafting, P opens Recipes, and Enter pays the selected `PrepareRecipe|detox_grove_red` row. The script expects one selected raw unit consumed, one original raw unit remaining and one `CleansedGrovePulp` with `vital:2`. Next B opens Brew, Space selects that exact pulp, and Enter brews one tonic. The probe checks the new tonic's actual `2d4` healing payload, not the result title alone.
- The optional raw preview selects the spare raw unit and checks the mix lacks healing. It never pays or drinks it. F5 archives the paid detox and clean brew independently. Fresh Continue compares exact item records, turn, position and HP. Drinking the clean tonic is outside this harness.

The private replay has not been run. Exact keyboard/recipe behavior after the current Editor refresh, the atlas leg and fresh Continue remain to be confirmed. Archive labels are one-time; a partially completed stage should be resumed from its saved position rather than rerun blindly.
