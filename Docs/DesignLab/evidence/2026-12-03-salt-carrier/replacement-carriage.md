# The salt-carrier's replacement carriage

The First Tent clan accepted a replacement for the carriage the salt-carrier broke. She delivered Wellmeet's missing filter sand, earned twelve drams and a piece of fire clay, and kept both when she left the party. The host released the clan's claim on her. The separate 120-dram cash settlement remained unpaid. All 13 checks passed in native Play run `62675e3901ed46aba91e79c66e844f5c`, with zero unexpected errors. [Field report](carriage-field.json.gz)

## How to take the job

1. While *The Clan at the Poles* is open, ask a host at the First Tent what carriage the clan would accept. Choose **I'll put those terms to her** to hear the offer on her behalf. Back leaves it open. [The host's offer](carriage-host-terms.png)
2. Recruit the original salt-carrier and speak to her in person. She asks to carry the sealed sack and collect the wage herself. **Yes. You carry it and collect the wage** makes the agreement. Back leaves her uncommitted. Before delivery you can speak to her again and withdraw. The field run took the affirmative choice. [The carrier's terms](carriage-worker-terms.png)
3. Accept the filter-sand request from the Wellmeet merchant. Find the original sealed sack in the pan south of town, pick it up and give it to the carrier through her companion pack. Return together. With both travelers within reach of the merchant, choose **let the salt-carrier deliver her replacement carriage**. The other delivery row explains how to retrieve the sack if you want to take the ordinary job yourself. [Parrit's counter](carriage-worker-handover.png)
4. Report the completed service to the host. In this run the player first dismissed the carrier in Wellmeet, then visited the First Tent and came back to speak to her. [Host's report](carriage-host-report.png) · [Worker on return](carriage-worker-return.png)

## What changed hands

The cord, oath and recruitment comparisons share the seed-65 Duelist's tick-1,220 Working save with three unspent points and 75 drams. This run resumed the recruitment branch at tick 3,710, after the player had spent two points, recruited the carrier and reached Wellmeet. The player had 39/43 HP and two healing tonics. [Common Working save](campaign-salt-working.sav.gz) · [Wellmeet party save](campaign-salt-wellmeet-party.sav.gz) · [How the party reached Wellmeet](rendezvous-field.json.gz)

| Tick | Observed action and result |
| --- | --- |
| 3,890–4,170 | Host #9620 gave the terms at the First Tent. Back in Wellmeet, the carrier agreed. F5/F6 restored her agreement, 100 drams and original provisions. [Agreed save](campaign-salt-carriage-agreed.sav.gz) · [Metadata](campaign-salt-carriage-agreed.json) |
| 4,430–4,480 | The six-pound sealed parcel `regional:65:wellmeet-filters:source` lay at (3,3) in the pan at (8,17). The player took it at 4,440, gave it to the carrier at 4,460 and returned across the local border with her. F5/F6 restored the same parcel inside her pack. [Loaded save](campaign-salt-carriage-loaded.sav.gz) · [Metadata](campaign-salt-carriage-loaded.json) |
| 4,710 | Parrit Westcloth #21559 stood at (18,6), the player at (19,5) and the carrier at (17,6). The handover consumed the parcel and raised Parrit's saleable silver sand from one measure to three. The carrier's purse rose from 100 to 112, and fire clay #23977 joined her two dried meats and one wild berry. The player kept 75 drams and received no clay. Parrit's purse stayed at 500. |
| 4,730–5,000 | Dismiss left the carrier independent in Wellmeet. Reporting at 4,920 earned the traveler 2,200 XP and 10 Tent-Right standing. The traveler reached level 5 with two banked points, 44/44 HP and both tonics. F5/F6 back in Wellmeet preserved the completed concern, the worker's 112 drams and clay, and the merchant's stock. [Settled save](campaign-salt-carriage-settled.sav.gz) · [Metadata](campaign-salt-carriage-settled.json) |

At tick 5,120 the same independent carrier, still at 20/20 HP, said, “I put that sand into the merchant's hands myself. Twelve drams and a piece of fire clay for my run. I earned them.” From the Wellmeet party checkpoint to this conversation the recorder counted **117 local inputs at 10 ticks each and 12 atlas steps at 20 ticks each**, totaling 1,410 ticks. These figures exclude the earlier recruitment journey. The route used known addresses and guided movement. [Actions, clock and dialogue](carriage-field.json.gz)

An earlier attempt reached Parrit with the loaded carrier, then stopped at tick 4,680 when his menu offered no worker handover. The successful run recorded all three positions and accepted the worker and traveler on different sides of the counter. In the earlier ordinary delivery the traveler could earn the same finite payment and leave the carrier at the First Tent. Reading the cord already freed her locally, while the oath provided three days of guest-right. None of these trips observed the clan attempting a seizure. [First counter attempt](carriage-first-counter.json.gz) · [Ordinary payment and custody](filter-delivery-field.md) · [Cord and dawn](README.md) · [Oath](oath-field.md)

## Regression checks

The isolated Unity Editor passed all 67 selected EditMode cases, including the ten replacement-carriage cases. These cover an existing Working save, the two conversations, genuine cargo, the payee, a second handover attempt, a rejected transaction and handover from opposite sides of the counter after saving and reloading the loaded pack. The old build failed at the new host offer as expected. [Unity test results](carriage-native-tests.xml.gz) · [Pre-change comparison](carriage-before-change.xml.gz)

The larger managed selections passed 104 of 104 regional cases and 195 of 196 concern and settlement cases. The failing case was the Cinderhold smith’s stock reconciliation, which also failed on the prior build. These suites overlap with the Unity selection. [Regional results](carriage-related-regions.xml.gz) · [Concern and settlement results](carriage-related-concerns.xml.gz) · [Earlier isolated smith failure](smith-control.xml.gz)
