# The salt-carrier at the First Tent

Two guided trips started from the same archived Cinderhold Duelist with 42 HP, five drams and two unspent points. Both reached the authored First Tent and found its two living hosts. The traveler knew the settlement coordinates. Neither trip changed the rules of the concern. [Original save and inventory](../2026-12-03-waterworks/README.md)

| Field trip | What happened |
| --- | --- |
| Stop when a hostile comes adjacent | The traveler withdrew at tick 7570 with 42 HP. A sari-snake had missed. Both hosts were still several cells away, and the traveler had yet to hear the pitch. This was a limit of the chosen approach. [First withdrawal](first-withdrawal.json.gz) |
| Keep walking through open cells | The same unspent starting character reached a host and accepted *The Clan at the Poles* at tick 7620 with 3 HP. A sari-snake dealt 4 damage, a sky-sari dealt 32, and a further 3 damage landed before acceptance. Bleeding continued after the traveler ascended to the atlas. The traveler died at tick 7650 before returning to the settlement. The recorder’s clock assertion failed on the death input. [Paid actions, damage and concern state](accepted-and-fell.json.gz) |

These encounters occurred before the carrier’s first placement. The travelers had no opportunity to read the cord for her, recruit her or extend guest-right. The camp wildlife and the kin named in the host’s pitch are separate. [Registered comparison](../../DL-016.md#registered-comparison--the-salt-carriers-next-home)

## Reading the cord with an untrained Duelist

A fresh seed-65 Duelist reached the First Tent without descending in Sill. At the Drowned Ledger, reading the tenth survey and reporting to its sorter earned 1,500 XP and 25 drams. At tick 760 the traveler had reached level 4 with 43 HP, 660 XP toward the next level, three unspent skill points, Ego 18 and 75 drams. The six starting blade skills were intact. The Sill warning and global Urqu activity were both zero. [Prepared save](campaign-salt-prepared.sav.gz) · [Save metadata](campaign-salt-prepared.json)

| Game tick | What the native run observed |
| --- | --- |
| 1130–1220 | Host 9620 offered *The Clan at the Poles* and the player accepted. The player visited the eastern neighboring ground at 1170 and returned at 1210, already past the dawn boundary at 1200. The concern was still Working. The original salt-carrier stood at (37,12) with 20 HP and no party leader. F5/F6 preserved that state at 1220, before the cord had been read. [Host’s pitch](salt-host-pitch.png) · [Shared Working save](campaign-salt-working.sav.gz) · [Metadata](campaign-salt-working.json) |
| 1220–2400, separate replay | The player waited beside the carrier for 118 paid turns, through the *next* dawn. No actor targeted her at the observed turns. She remained present at 20 HP, without guest-right, and the player remained at 43 HP. The concern was still Working. The recorder then reloaded the original tick-1220 save. [Dawn and restoration observations](cord-field.json.gz) |
| 1220–1330, cord route | Reading the original cord at (37,11) left tick 1220 and energy 1000 unchanged. One paid turn later the precedent was registered and the concern could be reported. Reporting to the same host at 1330 awarded 2,200 XP and 10 TentRight standing. The traveler reached level 5 with 1,800 XP toward level 6, four banked points, 44 HP and the same 75 drams. [Original cord on screen](salt-oath-page-0.png) · [Native report](cord-field.json.gz) |
| 1410 | After another visit to the eastern neighbor and a return, F5/F6 restored the completed concern and the same living carrier at (41,10) in the First Tent. She still had 20 HP and no leader. The player’s party was empty and Recruit capacity was zero. [Restored return](salt-return-restored.png) · [Final save](campaign-salt-cord-return.sav.gz) · [Metadata](campaign-salt-cord-return.json) |

The native run passed all eight checks with zero unexpected errors. The three save pairs were written on December 3, 2026 at 20:04:17, 20:04:30 and 20:05:26 UTC. The recorder counted 236 paid inputs across both timelines, including the 118 waits later reversed by F6. The route used known settlement addresses and local pathfinding. It establishes the reward for reading the cord and the carrier’s continued independence on this visit. The first dawn passed while the traveler was away. The next dawn passed in person without an attack on the carrier. Other days, an actual pursuer and an escort to Wellmeet would need their own observations. [Action windows, actor observations and checkpoint hashes](cord-field.json.gz)

## An escort through the eastern pans

From the populated tick-1220 save the Duelist spent two points on Persuasion and Recruit, leaving one banked. Dismiss cost zero. The original carrier declined a roll of 9 against 10. The player waited through the real cooldown, caught up with her, and rolled 18 on the next invitation. She joined at tick 1700. The group crossed the First Tent’s eastern border at tick 2340 and the next border at tick 3140. The same living carrier occupied the companion slot after each transfer.

On the approach to the third border the traveler took melee and bleeding damage. The escort stopped at tick 3830 in (7,17), with the player at 10/43 HP and the carrier at 20/20. Both were still there after F5/F6. This branch tried no medicine. It demonstrated recruitment and two physical crossings. Wellmeet, the merchant and dismissal remained ahead. All five recording checks passed. [Native route and invitation rolls](escort-field.json.gz) · [Final save](campaign-salt-escort-outcome.sav.gz) · [Metadata](campaign-salt-escort-outcome.json) · [At the stopping point](salt-escort-outcome.png)

The other traveler kept the earned points, gathered the salt and became a sworn host. The carrier stayed independent under a three-day covenant. [Salt deliveries, standing, protection and expiry](oath-field.md)

## The northern border

On a separate replay the same carrier accepted the first invitation. The northern route crossed three local borders. At tick 2560 the party entered (7,16) at its southwest corner. The traveler stood at (0,24) with 39/43 HP and both healing tonics. The 20-HP carrier occupied the cell immediately north, and a viper occupied the cell immediately east. The first route recorder stopped because its pathfinder required an open square on at least one side of a diagonal. F5/F6 preserved both members and their positions. The continuation below loaded those exact saved bytes and tested the ordinary movement key. [Northern route and map](escort-north-field.json.gz) · [Saved party](campaign-salt-escort-north-outcome.sav.gz) · [Metadata](campaign-salt-escort-north-outcome.json)


### Two ways out of the corner

From tick 2560, the player pressed Up-Right once. That ordinary paid input reached the empty grass at (1,23) at tick 2570. The viper dealt 3 damage, leaving the traveler at 36/43 HP. The carrier remained at (0,23) with 20 HP and both tonics stayed in the pack. F6 then restored the original tick-2560 save, including the traveler at 39 HP, the carrier and the viper. The player could leave the corner without issuing a companion order. [Ordinary diagonal on screen](salt-escort-ordinary-diagonal.png) · [Both inputs and the verified rewind](escort-reentry-field.json.gz)

On the second route, the carrier’s **Step Aside** command moved her from (0,23) to (0,22) in one paid turn. The traveler had 32 HP afterward and walked out of the corner on the next turn. They continued east in (7,16). The first healing tonic raised the traveler from 23 to 41 HP at tick 2590, and the second raised HP from 27 to 40 at tick 2730. By tick 2870 the traveler had 11/43 HP at (28,23), activating the recorder’s withdrawal threshold. The same recruited carrier was alive at (24,23) with 20 HP. F5/F6 preserved the party, both positions, one banked skill point, 75 drams and zero tonics. The party stopped before Wellmeet. Dismissal, the carrier’s response on a later visit and the proposed parcel work remain untested on this journey. [Final field screen](reentry-salt-escort-outcome.png) · [Outcome save](campaign-salt-escort-reentry-outcome.sav.gz) · [Metadata](campaign-salt-escort-reentry-outcome.json)
