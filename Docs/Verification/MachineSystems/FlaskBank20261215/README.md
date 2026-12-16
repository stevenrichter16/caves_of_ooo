# Choosing water or mire with one empty flask

At the Sodden bank I wanted a drink for later. Could I tell which edge would fill my only glass, and how much I would leave behind? The old pack and C rows made me translate (15,12) and (15,11) from my position. Removing the location would make two pools of the same liquid indistinguishable. A second prompt would get in the way of a quick refill.

The pack now names one reachable direction per visible supply, preferring water underfoot when that is one of its contacts. C names the edge I pointed to. A tray identifies itself and previews the draw and remainder. A hidden anchor, an extra offer per edge or spending a different pool would invalidate that choice. Use the edge for directions and the source for payment.

## Two choices from the same checkpoint

Private Mac GameBootstrap, keyboard input, earned PeatWater20261215/reedbank-drank. Overworld.16.8.0 at (16,12), tick 3050, 40/40 HP. No additional items or water supplied. Canceling after reading both C offers and the pack left the tick, glass and stocks unchanged.

| Action | Tick | Flask 10346 | West water 10327 | Northwest mire 8822 |
| --- | ---: | --- | ---: | ---: |
| Start or cancel | 3050 | Empty | 70 | 60 |
| Pack, west, then fresh Continue | 3060 | 4 water | 66 | 60 |
| C, northwest, then separate fresh Continue | 3060 | 4 bog mire | 70 | 56 |
| Water branch only, drink one and top up through C | 3080 | 4 water | 65 | 60 |

Only the water branch offered a drink. Both C previews matched the amount actually left. The top-up spent just the missing measure.

![Before, the flask listed map coordinates.](1-old-choice.png)
![The same flask now offers water west and bog mire northwest.](2-pack-both.png)
![Take four water from the west bank and leave 66.](3-finite-0.png)
![Take four bog mire instead and leave 56.](4-finite-1.png)

## Scope

Unity 6000.3.4f1 on Apple silicon. The initial focused run failed 11 of 162 cases on the old labels. All 890 final focused cases passed. Native checks include all five measured vessels with each registered liquid, underfoot and eight directions, shared edges, separate supplies, hidden contacts and a tray. The tray and shared contacts were native checks. No mire use, controller, whole regression, public rebuild or Intel run. Private build took 18.9 s with four warnings and zero errors. This is a build time, not a gameplay benchmark.

Independent design, source and recorded play reviews found no blocker. A separate isolated traveler Continue retained tick 24337, 11/43 HP, 32 pack entries and three existing effects. All four production save hashes matched. Original logs, scripts and captures are in ~/coo-verification/runs/FlaskBank20261215.
