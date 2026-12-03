# The tatterjay and its hatchet

The pre-play survey sampled every collector assignment in seeds 29 and 64 on the current version-35 manifest. In the marked Unity Editor, two of six seed-29 assignments and one of five seed-64 assignments placed a collector. At seed 29 (13,8), the bird began at (11,14), its hatchet at (13,14), and its crate at (17,18). A hostile marlback began at (16,19), one square from the crate. In the accepted seed-64 placement the nearest viper was 20 squares from the bird. The detached survey had no player or paid turns. [Detached Unity survey](detached-survey.json)

All 208 selected Unity EditMode cases passed at source `40b56a807`. The nine fixtures covered satellite placement, collector actions and interference, the starting kit, skill ownership, and physical and splash throws. The tests ran in Unity 6000.3.4f1. The field run below tested a new traveler in the same version of the world. [Full Unity results](unity-regression.xml.gz)

## A west-edge traveler who watches

A fresh, uninvested Hurler descended in the neighboring surface and walked east. The crossing took the traveler from (79,14) to (0,14) at tick 470. Getting there cost two atlas steps and 42 local inputs from the start of the guided route. Both the tatterjay and marlback were visible on arrival. The bird had 8 HP, the marlback had 15, and the home crate contained six gold coins. The original hatchet lay two cells east of the bird. [Arrival screenshot](west-arrival.png) · [Arrival F5](passive-arrival.sav.gz)

The traveler waited seven turns. On the second wait the bird held the hatchet. After the sixth it was still at full health, carrying the tool at (16,17) with the marlback next to it. During the seventh, the bird deposited the original hatchet and the marlback killed it with one 8-damage hit. The combat log shows the deposit followed by the killing blow. The traveler ended at 40 HP. F5/F6 retained the six coins, exactly one copy of the hatchet in the crate, and the absence of the bird. All five native checks passed with zero unexpected errors at source `115acb940`. [Keyboard record](west-entry-passive.json.gz) · [Deposit and killing blow](after-seven-waits.png) · [Outcome F5](passive-outcome.sav.gz)

Waiting obtained the goods for free on this run. Keeping the bird alive would have required acting sooner. As neither animal was injured on any observed player turn, the run offered no opportunity for selective healing. The visibility and coordinates establish what the observer saw. They do not establish a clear projectile path. The next comparison should try intercepting the pursuer with ordinary movement or equipment and document any actual wound before testing either specialization.

## Three fresh passive approaches

| Fresh Hurler | Paid waits | Result at the end of observation | Original hatchet |
| --- | ---: | --- | --- |
| First | 7 | Bird died in the deposit turn. Marlback dealt 8 damage. | In the home crate |
| Second | 4 | Bird died while carrying the tool. A hit for 11 removed its 8 remaining HP. | On the ground at (14,15) |
| Third | 7 | Bird completed the deposit and survived a hit for 7. | In the home crate beside its six coins |

All three runs passed their five observation and restoration checks. In the third, F5/F6 retained the 1-HP bird and its delivery. The marlback still had 15 HP. The player did nothing in this run after arriving, so the registered goal of a living bird at the instant of delivery was already achievable. The bird's later survival was not observed. The three fresh sessions show different outcomes from the same seed and approach. They do not estimate their frequency. [Second run](west-entry-second.json.gz) · [Third run](west-entry-third.json.gz) · [Living bird at delivery](one-hp-delivery.png) · [One-HP outcome F5](one-hp-delivery.sav.gz)

## Four ordinary daggers from the same arrival

In another new game, standing aside cost the bird its life in four waits. It dropped its hatchet before reaching home. F6 restored the exact western arrival at tick 470, including the original bird, marlback, gear, stock and clock. On the active branch the Hurler stayed at (0,14) and threw the four starting daggers with ordinary throws. The fourth killed the original marlback. All four daggers landed on the ground. The traveler then waited 27 turns, and the living 8/8-HP bird deposited the original hatchet beside the six coins. The traveler remained at 40 HP. F5/F6 retained the completed delivery. All eight checks passed without unexpected errors at source `ce6c16730`. [Matched keyboard report](matched-ordinary-daggers.json.gz) · [Original F5](matched-dagger-arrival.sav.gz) · [First aim](first-dagger-aim.png) · [Living delivery](dagger-defense-delivery.png)

This gives an uninvested traveler a practical defense. The price in this run was four weapon throws and their subsequent separation from the traveler. Retrieving them was outside the observation. F6 restored the same start while future AI and damage rolls could vary. The route used full-map knowledge to choose an unobstructed trajectory. A human player's discovery of the shot remains untested.
