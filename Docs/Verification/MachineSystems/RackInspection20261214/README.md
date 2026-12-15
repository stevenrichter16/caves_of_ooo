# Inspect a quartermaster loan before paying

December 14, 2026 · Mac player, private profile · Tally

At Ossik’s counter the traveler had 39 Ink. Previously F1 left the rack unchanged and selecting a loan spent Ink. The same traveler can now choose a row or press F1 to read the actual loan. Only **Rent** spends Ink. Returning to the list keeps the selected row and skips the text delay.

- [Rack after Back](back.png) and [preview](inspect.png). Canceling left turn 29,237, 39 Ink and the rack inventory unchanged. Selecting the same offer with B and confirming once transferred item 95134 for 33 Ink. A fresh Continue kept the same item, paid amount and balance of 6.
- [Short of Ink](short.png). The 72 Ink offer showed a 33 Ink shortfall. After Continue, inspecting the absent sieve showed Back only. The harness initially expected a stocked sieve. Repeating the visit checked the empty row, then [the available scraper](tool.png). The 9 Ink tool showed a 4 Ink refund and a 3 Ink shortfall. Both inspections left turn, loan and funds unchanged.
- A separate copy of the normal save loaded and resaved on turn 24,337 with 11/43 HP, 32 inventory entries and the three existing temper effects intact. The four original save and backup checksums matched. No save format change.
- Before implementation 17 of 18 new checks failed. All 174 focused EditMode cases passed, including 19 preview cases after adding condition changes. The checks cover all nine authored rack choices, capacity, stale offers and ordinary replies. Only Tally was played in this pass. Mouse and controller were not independently exercised. The separate library shelf uses a different world action.
- Local logs, save comparisons and private player captures are under `~/coo-verification/runs/RackInspection20261214`. The Mac test player built with four warnings. No performance benchmark or full regression run.
- Independent source and recorded-play review found no blocker. The reviewer also matched item 95134 and its 33 Ink receipt across the cancellation, payment and continued saves.
