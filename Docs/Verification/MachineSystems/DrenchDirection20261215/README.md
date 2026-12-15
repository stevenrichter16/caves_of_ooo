# Which creature will get wet?

At Morrowfast, the traveler stood between a public collecting frame and two sari-snakes. The flask offered [two identical options](before.png). Each cost one water and warned of provocation. Guessing wrong could matter as much as choosing whether to use the water.

## The smallest useful change

Show the direction on each [nearby creature choice](directions.png), including a fire clay rescue. This keeps the existing one-step choice, still warns about provocation and leaves self-care and the scenery menu alone. There is no extra targeting screen. An adjacent visible part of a large creature can supply the direction. Its hidden anchor cannot. A new contact or a rescue that would now provoke needs a fresh choice.

The remedy would fail if choosing southeast could wet the southern snake, if a hidden creature appeared in the list, or if a failed rescue still announced success. The last problem actually occurred in the first round of testing. Revealing the test creature let a “Wet” word appear even after a later interruption invalidated the payment. The effect and its normal lifecycle still run immediately. Only the word waits for the action to succeed, when the effect must still be present. Other status applications keep their normal timing.

## Matched play and reloading

At tick 3600 on (59,9), the liquid flask 9873 held 12 water. The old menu had two identical rows. In the new menu, backing out preserved both dry creatures, all 12 water and the clock. Each successful branch spent one water and reached 3610. After restarting the private Mac player, we checked both creatures using C and Examine.

| Chosen direction | South at (59,10) | Southeast at (60,10) | Flask | Traveler HP |
| --- | --- | --- | --- | --- |
| South | 99% drenched | Dry | 11/12 | 16/44 |
| Southeast | [Dry](dry.png) | [99% drenched](soaked.png) | 11/12 | 18/44 |

The southern snake was urqu:-1:s0 and the southeastern one urqu:-1:s1 in the active zone. Their identities and individual effects survived Continue. Different attacks explain the health difference. The first attempt south ended with a Rejoinder and a corpse on that square. It is excluded from the table. The early diagnostic's raw HP field for the snakes was invalid. Only the in-game reader and the saved traveler health are used.

## Limits and tests

- Native RED had 25 failures in 48 cases, plus two failures for a stale rescue and an interrupted payment. Making the targets visible exposed two aura-test mismatches. Separating the “Wet” text from fire aura events isolated one real false notification in four cases. The final focused run passed 865/865.
- Coverage includes Waterskin, DrawgourdShell, SunbladderShell, RaingourdCup, LiquidFlask, TonicFlask, ClayFlask, GreybladderCup, WritingInkVial and FireClay. Tests cover eight directions, allied and hostile recipients, multi-cell visibility, stale movement, self and scenery, an extinguished flame, rollback, active versus expired wetness and ordinary status notifications. The live comparison used a liquid flask on two creatures. No claim of live clay rescue, shock or safety.
- Isolated current traveler continued and resaved at tick 24337 with location, purse, 11/43 HP, all 32 inventory entries and three effects on item 2075 unchanged. All four production hashes matched. No save format change.
- Independent design, source and recorded-play reviews complete. Apple M5, Unity 6000.3.4f1, private GameBootstrap Mac via ordinary keyboard controls, four build warnings, zero errors. No performance, whole-suite, Deck or public package claim. Local evidence under ~/coo-verification/runs/DrenchDirection20261215 includes record.log, south-retry.log, compare.log, compare-s.log, save.log and release.xml. Gallery sheet 28.

For future target choices, test at least two identically named neighbors that can actually be seen. A hidden fixture masked a player-visible failure.
