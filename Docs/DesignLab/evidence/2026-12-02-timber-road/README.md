# The timber road home

The Peat Works expedition has two decisions on different scales. A traveler carrying only timber can go straight home by the world map. Returning for the sumpsieve they watered costs time and supplies pads for dressings. On foot at Cutbank, the live weather changes which path to the bed or the other shore costs less time. [Campaign and registration](../../DL-013.md)

## Controlled routes

The fixture loads the finite glade basin and takes a real waterskin. Filling it supplies three drinks. It places the traveler at selected starting points, supplies a sound hatchet and the service fee, selects the weather windows and schedules the traveler alone. The traveler still makes ordinary moves, chops the actual works frame, takes cord from the locker, spends water, gathers the actual plant, pays for repair and service, and reloads. The following times are world ticks for a seed-64 traveler. [Full expedition results](watered-expedition.xml.gz) · [Five initial walking comparisons](controlled-walks.xml.gz)

| Decision and endpoint | Observed cost and stock |
| --- | --- |
| From the works, take timber directly home by map | 60 ticks to the shelter center, 160 through repair. Two timber remained. The player kept both cords and collected no spur pads. |
| From the works, take the map but stop for the watered plant | 460 ticks through the same repair. The player collected two pads and a seed. One pad, one cord and two drams at the bench bought a dressing. |
| Walk all the way from the works | Reaching the east fork alone cost 810 ticks. A traveler who needs only timber has a shorter option. |
| Fair weather from east to west on foot | Low peat took 440 ticks and the firm bank 540. With an actual harvest on the way the costs were 450 and 550. |
| Sustained rain from east to west on foot | Low peat took 655 ticks and the firm bank 540. With the harvest, the costs were 660 and 550. |
| Rain begins halfway through the low route | Continuing west on soft peat took 325 more ticks. The firm spur and bank took 290. Both brought the four timbers out. |
| A shower clears during the crossing | With 19 wet entries low peat won by 5 ticks. At 20 the two routes tied. At 21 the bank won by 5. This break-even applies to the measured traveler and routes. |

Both principal dry paths were checked against an unrestricted eight-direction search across the generated dry terrain, including the edges and mixed routes. The original straight wet line remained physically open. Three unprotected steps cost 30 ticks and reduced health from 40 to 37. A saved v32 crossing retained its former dry bank. Its 54 steps took 540 ticks in both kinds of weather. Without watering on this specific excursion, the spur sprout stayed dry and unripe, and the traveler kept all three drinks. [Route, crop, weather and legacy cases](watered-expedition.xml.gz)

## Tests that changed the design

- The original crossing had no weather-priced low path. The first sketch tied the direct mire line at 40 steps. Introducing two bends produced a 44-step low path. [First failure](before-low-track.xml.gz) · [Matched baseline with legacy control](before-matched-routes.xml.gz)
- Map travel bypasses the entire crossing. Testing the optional spur plant added a reason to stop on return. The probe failed against the first playable version, where the plant was absent. The shipped design uses the existing species’ growth and water costs. [Missing plant](before-spur-crop.xml.gz) · [Watered and dry returns](watered-expedition.xml.gz)
- A compiled mutation kept the weather signal but charged zero for every rainy low-peat step. The timed comparison detected that the supposed wet route still took 440 ticks. [Exact mutation](ignored-rain-mutant.diff.gz) · [Failed comparison](ignored-rain-mutant.xml.gz)
- The initial Unity generation-only run passed 43/43. The broader run later loaded the shipped liquid definitions and exposed an older assertion that always expected plain water underneath mire. With those definitions loaded the terrain carries bog mire, an aqueous liquid. The corrected fixture checks the actual coating in either registry state. [Baseline native result](baseline-unity.json.gz) · [Earlier regression](first-native-regression.json.gz)
- The first keyboard recorder bought the real hatchet but tried to read an already-open two-page shelter notice twice. The next trip read the notice and drew water, then ended on the southern bank when its generic movement guard refused the next step. The raw reports retain the exact inputs and stopping points. [First trip](first-keyboard-trip.json.gz) · [First watering trip](first-watering-trip.json.gz)

The standalone regression selection ran 249 cases covering footing, weather, crop elapsed time and watering, shelter services and generation. Several selections overlap. [Standalone regression](footing-and-shelter-core.xml.gz)


## Published saves and notice text

The first published timber-road commit, `83622ad78`, used v33 for the weather-sensitive track. Adding the sprout under that same version gave a returning player different sites depending on which they had visited before updating. Three v33 cases reproduced the misplaced crop. The v32 control passed, and both v34 cases were rejected while v33 was still the latest recognized manifest. [Failing six-case comparison](save-versions-red.xml.gz)

The revised builder reads the saved exploration version when a site first generates. V32 keeps the original cutbank. V33 adds the low peat, firm spur, live weather notices and hatchet directions. V34 also adds the waterable sprout and the dressing directions. The crossing plan places the plant only inside the v34 branch. The shelter bench’s watering advice requires its own v34 marker and the version of its recorded world. An older bench bearing the track-notice marker keeps its original advice. The load path continues to restore previously visited sites from disk. [Generation version gates](../../../../Assets/Scripts/Gameplay/World/SoddenDistrict.cs) · [Bench reader](../../../../Assets/Scripts/Gameplay/World/SoddenPreparationPart.cs)

Six save/load cases recorded the first site’s notice identity and text, then loaded the other two sites for the first time. All six passed in the 257-case standalone run. A separate comparison compiled the published notice writer from `83622ad78`. At seed 64, every v32 and v33 shelter, crossing and works notice matched its published stored text byte for byte. The v33 Examine text kept that wording with the local weather prefix where applicable. That run passed nine cases, including the six save/load cases above. [257-case result](save-versions-green.xml.gz) · [Published notice comparison](published-notices.xml.gz)

## Earlier Works art failure

The expanded Unity run exercised 678 cases. Its failures identified three district crop-count expectations and a western-notice removal test that needed to distinguish the two shores. It also reported missing 3D models for the field rig and still case at the Works. Restoring the reviewer’s pre-expedition Assets at `5f7a946c3ad768ee30480f7236f2a967805940f3` in the verification clone and running all 38 district art cases reproduced that same failure for those two props. [First expanded run](first-expanded-regression.json.gz) · [Pre-expedition art control](baseline-works-art.json.gz)

## Restoring matched departures

The next seed-2 trip reached the southern bank and found the bandfrog standing on the intended path. The traveler walked around it, watered the spur, acquired the timber and cord, then took the map home for a dressing. The bench recorded two timber remaining and the spur bed stayed standing. The recorder tried to replay this trip by pressing F6. A normal zone-transition autosave had replaced the Works departure with the later shelter arrival. That run supports one actual homecoming and cannot supply a matched comparison. [Keyboard actions, save failure and stock](first-atlas-return.json.gz)

## Ordinary keyboard trip

The seed-2 Duelist picked and filled a glade drawgourd, bought a hatchet from a Tine merchant for 28 of 50 drams, and found a dry young sumpsieve at the halfway spur. One water charge was spent on that plant. At the Works the player read the tally, emptied the locker of real stock and cut the four-timber frame with the purchased hatchet. From the same F5 at tick 3020, all three returns repaired the same bench and made a dressing. Each left two timber, one cord, one pad and 20 drams. Taking the map straight home cost 330 world ticks and harvested the home bed. Stopping at Cutbank by map cost 440 ticks and kept the home bed standing. Walking from the Works cost 1800 ticks and also kept the home bed standing. [Full keyboard report](matched-native-trip.json.gz) · [Works tally](timber-works-route-advice-page-0.png) · [Ripe plant on return](timber-ordinary-arrival-ripe-at-return-page-0.png)

On the walk home the east notice showed fair weather at tick 3480. Rain arrived at tick 3600. Staying on the low track completed the crossing in 630 ticks, with 34 wet moves out of 46. The two matched sustained-weather comparisons included the crop harvest and pickup. Fair low took 480 ticks and the high bank took 560. In rain, low took 690 and the high bank 560. Someone who started low could climb the halfway spur and finish in 625, saving 65 ticks over staying low. All six walks finished at full health. Times include paid keyboard actions. The seed-64 controlled tests used the shortest computed routes and a different harvest action. [Fair fork](timber-fair-fork-page-0.png) · [Rain at the fork](timber-rain-fork-page-0.png) · [Ground Examine](timber-rain-low-ground-page-0.png) · [Exit onto the bank](timber-escape-firm-bank.png)

The first complete journey passed 17/17 checks over 989 local actions and nine map steps. F5/F6 restored the repaired bench, the consumed spur bed, the standing home bed, the empty locker and the player's equipment and supplies. For matched comparisons the observer copied the actual F5 bytes and restored that hash to the isolated Quick slot when travel autosaves had replaced it. Outbound waiting cost zero turns on this trip. Matching the two sustained conditions took 12 and 120 ordinary waits. The driver knew the shops, terrain and future weather windows. The player could see the immediate conditions and read the conditional advice. A person has yet to try this route unaided. [Repaired shelter](timber-repaired-shelter.png)
