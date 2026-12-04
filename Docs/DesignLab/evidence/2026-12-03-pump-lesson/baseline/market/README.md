# Buying fire clay on the workshop trip

The traveler could buy one fire clay for **3 of her 17 drams** from the workshop town’s merchant. From the actual tick-6180 Cinderhold save, she kept the salvaged axe head, twelve oil, and twelve brine. The trader’s purse rose from 500 to 503, the traveler’s fell to 14, and the one clay moved from shelf to pack. The transaction itself advanced the clock by zero ticks. [Native workshop save](../../native/field-first-camp/campaign-pump-oil-carried.sav.gz) · [Transaction and route receipts](receipts.txt)

| Route to one clay | Ordinary floor moves observed | Cost or condition |
| --- | ---: | --- |
| Cinderhold, starting at the settled tray | 36 | In the loaded native town, merchant #20466 at (21,6) sold the original clay #20475. |
| Sumphold, starting at town arrival | 8 | Merchant #23197 at (35,6) sold one clay for 3 drams. Visiting Sumphold on the way back adds a descent and ascent. Cinderhold to Sumphold to the Causeway is still thirteen atlas moves, nine plus four. |
| Cinderhold, buying while visiting the public provision chest | 56 total, with or without buying | A separate replay from tick 5270 generated the town. After taking the same tonic, the walk to the merchant and then the tray took 2 + 35 moves. Walking straight from chest to tray took 37. |

The workshop comparison used the town and NPC positions saved by the native run. The Sumphold and provision-route controls instead generated a fresh town using the standalone runner and began at its standard arrival. NPCs stayed in place throughout each controlled walk. Each step used production movement and player end-turn processing. The comparison omits combat, NPC scheduling and keyboard travel between zones. The atlas distance is measured from the map coordinates. The sampled shop, container and loose stocks offered zero spare empty liquid vessels across fourteen traders in the loaded workshop town and ten in Sumphold. [Original Causeway arrival](../../field-source/Quick.sav.gz) · [Managed runner scope](../../../../../../Tools/EditModeRunner/README.md)

## Reproduce

From this directory, run `python3 replay.py /path/to/EditModeRunner/bin/Debug/net8.0` with a built standalone runner, Python 3 and a .NET SDK. The script verifies both saved binaries and their sidecars, compiles the probe into a temporary directory and reloads its source independently for each of the four trials. It prints the two purse balances, custody, stock, floor steps, and the trade clock. [Replay script](replay.py) · [Purchase and movement code](MarketReplay.cs)
