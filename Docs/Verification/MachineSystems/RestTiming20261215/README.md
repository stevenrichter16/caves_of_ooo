# How long will I sleep?

At a drover’s camp the choices used to be “sleep in bed” and “sleep until the next time of day”. Which would give you more daylight? The longer label can be the shorter sleep.

Keep the existing two actions. Use the same clock as the chosen rest, the sidebar’s local names and the existing rounded estimates. The finite hearth keeps healing and fuel in the row and timing in the hint. The guest beds still say “free”. No new confirmations, promises about safety or changes to prices, fuel or recovery.

![The bedroll is right next to you. Step onto it to sleep.](1-step.png)
![At the drover’s camp, a short sleep costs about an hour. Height is about four hours away.](2-choice.png)
![Just before Height, waiting for the light takes less time than a normal sleep.](3-choice.png)
![The Sumphold fire offers a short rest or a wait until Dusk.](4-choice.png)
![Continue at Dusk. The next change of light is Dark, six hours away.](5-again.png)

## In the private Mac player

At Overworld.10.11.0 a Workshop traveler walked seven steps from (15,15) to a drover’s bedroll at (19,19). The old menu did not name the next period or say how long either choice took. A matched walk to (18,19) put the traveler between the bedroll and the campfire. At tick 3700 both predicted four hours until Height. Only the bedroll required a step onto it. Back kept position, health and time.

| Starting state | Ordinary rest | Wait for the light |
| --- | --- | --- |
| Bedroll, 3710, 343/400 HP | 3770, 400/400 | Height at 3900, 400/400 |
| Same bedroll after three ordinary sleeps, 3890 | 3950 | Height at 3900, only ten ticks |
| Sumphold fire to the northeast, 8820, 2/40 HP | 8880, 40/40 | Dusk at 9000, 40/40 |

The two waits from 3710 and 8820 each survived a fresh Continue. The next options were then Dusk and Dark, each six hours away. The first Sumphold script incorrectly expected three hours. The difference is 180 ticks, or 3.6 hours, so the displayed “about 4 hours” was right. Both choices were then exercised from the same saved state. Estimated hours help compare choices without replacing the saved tick count.

## Scope

14 of 73 cases failed against the earlier labels. All 703 targeted EditMode checks passed after the change. The native checks include an underground name, a clock limit, ordinary beds, both guest bed IDs, a full period from an exact boundary, and finite fire costs. The guest bed checks cover timing text. The private walks did not test underground sleep, an interrupted sleep, guest access or finite fuel consumption. The adjacent bed refused sleep and explained how to reach it. No full regression or benchmark.

Independent reviewers checked source and the recorded choices. The isolated current traveler loaded and saved again at 24337 with the same position, HP, 705 drams, 32 carried entries and three tracked effects. The four original file hashes matched. Apple M5, Unity 6000.3.4f1, private build with four warnings and no errors. Original captures, test logs and save comparisons are in ~/coo-verification/runs/RestTiming20261215.
