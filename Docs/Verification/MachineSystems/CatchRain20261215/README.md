# Catch rain from a carried vessel

At the Morrowfast allotment during a shower, can a traveler take the one drink that fits in a flask and leave the other two measures for later?

## Decision

In the old private player, a traveler walked three steps to the west frame, drank one measure, then tried to refill. C offered the last measure that fit. The same flask listed 23 actions without Catch. The full-vessel message had also suggested carrying a vessel the traveler already owned.

A pointer to C would have explained the omission but required leaving the selected flask. Instead an adjacent, disclosed collecting frame now offers a one-turn fill directly on that exact vessel. The direction, amount, resulting fill and shared remainder are visible before payment. Both entry points share the same collection transaction. Full vessels get a remedy at the frame. A waterskin's ordinary fill option points to Catch when only rain is available.

Keeping the choice tied to the frame matters. If a plain awning worked, an unseen frame gave away its location, or using the pack produced extra water, the convenience would change the resource. No new weather, passive filling or storage state was added.

## Ordinary controls in a private Mac player

- Two fresh starts from tick 2330 at (59,9) with flask 9873 at 11/12. Back from [the flask](pack.png) or [C northeast](frame.png) preserved the clock, water and allowance. Accepting via either menu reached 2340, filled the flask to 12/12 and used one of the three measures. Sari-snakes hit for two and five respectively. These are matched costs, not identical health outcomes.
- A fresh Continue retained that first fill. To see what the second frame could offer, the traveler poured out the flask here, walked to (63,8) and used C east at 2390. [Only two remained](remaining.png). The action reached 2400 as the shower ended. The frame reported fair weather. Fresh Continue kept the same flask at 2/12 and the shared record at three spent in interval 3. There was no Catch on the flask. The extra northeast look after loading was at grass.
- Separate earned branch with empty [writing ink vial 17124](vial.png). Waiting near the east frame until the shower at 19200 let the traveler catch three in one action. At 19210 the vial held 3/25. The frame reported a used allowance both before and after a fresh Continue, while the shower was still active.

The pack made choosing a receiver immediate. The frame was still useful for comparing what would fit. A shared remainder should be visible at both points of decision.

## Checks and limits

Initial focused run had 29 failures and 37 passes. All 66 passed after the shared action. Two further wording checks failed before the full-vessel and waterskin fixes. Final focused EditMode run passed 553/553. Native tests covered Waterskin, DrawgourdShell, SunbladderShell, RaingourdCup, LiquidFlask, TonicFlask, ClayFlask, GreybladderCup and WritingInkVial. They covered capacity, a second frame, last measure, an ordinary awning, hidden or dirty frames, wrong liquid, stale choices, changed weather, ownership and interrupted transactions. Only the liquid flask and writing vial received rain in live play.

Independent design, source and recorded-play reviews found no remaining blocker. A separate copy of the current traveler continued and resaved at tick 24337 with the same zone, location, 11/43 HP, purse, 32 inventory entries and three effects on item 2075. All four original hashes matched. Private GameBootstrap keyboard play on Apple M5, Unity 6000.3.4f1, four build warnings, zero errors. No whole-suite, performance, Deck or public app claim. Local receipts under ~/coo-verification/runs/CatchRain20261215 include before-field.log, record.log, release.xml and save.log. Gallery sheet 27.
