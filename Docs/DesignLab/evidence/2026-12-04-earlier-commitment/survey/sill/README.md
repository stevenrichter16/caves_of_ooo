# Sill’s well and the Gantry registrar

The same seed-65 traveler left the finite-flask trial at tick 2570 with 5 drams and one silver sand. Each fork walked to Sill, approached the same well keeper, then went to Gantry and countersigned the exchange’s five. Each returned to Sill after reporting to the registrar.

| First decision | Work and trade in Sill | At Gantry | Back at the well |
| --- | --- | --- | --- |
| Rebuild by hand | Ask the village elder for the manual. Give the keeper the loose sand and follow the repair conversation. Report for 10 drams. | Gantry hears the news. Signing five pays 10 and gives the exchange rate of ×0.95. | Stable hand repair, two waterskins, ×0.97. Purse 25. |
| Hire the Concord | Withdraw the three grimoires from the existing chest beside Yevven Reedfall. Sell them for 22 drams each, pay 60 for the mason, then report for 10. | Different news. The same signing action, pay and rate. | Stable contract, visiting factor, one waterskin, ×1.04. Purse 31. |
| Decline the concern | Keep the sand and money. Leave the well fouled. | Signing, pay and rate still available. | Fouled well, one waterskin, ×1.00. Purse 15. |

The two forms of repair differ in material cost, ownership and ongoing local trade. At the distant registrar this choice supplies news. It leaves the specific work we tried available on identical terms.

[Original save pair](../../../2026-12-04-optional-detour/source/) · [Three branch receipts](managed.log.gz) · [Sill actions](SillSurvey.cs) · [Shared travel driver](TravelReplay.cs)

Run `python3 replay.py sill /path/to/EditModeRunner/bin/Debug/net8.0` from this directory. The replay checks both archive hashes. It loads the ordinary save with the native serializer, walks each local step with the movement system, travels on the atlas, trades original possessions and invokes the production dialogue and concern handlers. Full encounter scheduling, lighting and UI timing belong to the Editor comparison. This managed replay computes visibility for the reached interaction, so its local step counts describe the path taken.

The unchanged-game runs used the preserved DL-022 managed assembly (SHA-256 `88537ae114b66b07ff710baf89df45b271bd483c6055632e0ec50cc676b940ee`) and the checked-out DL-023 content. Cold regional generation can change resident names, stock and entity IDs across builds.
