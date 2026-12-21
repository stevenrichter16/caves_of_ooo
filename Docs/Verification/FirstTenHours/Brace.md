# A trap under the bank and a stake in the weir

[Campaign and launch](README.md) · Phase 3 B and C · Duelist 212250636 from [Roll](Pinch.md) and [the first crossing](BankWalk.md). Guided native play on the same character. Keyboard bridge at 1024×640, Dec 21 UTC. About 3½ active minutes on Reed and five between Haul, MixedHaft and TineWorks from 12:09 to 12:23. Brace on faef48324, Assets aaa2a539b9101306ee074717c2b62a6ac34a1279. No console exceptions or assertions. Four warnings, zero build errors.

## A day's work away from the water

Reed on Roll, Continue Cord9800. Wove a net for two cord, went one east to Morrowfast, looked for a trader. Tried the wrong side of a [worktable](Brace/Reed-knot.png) and took it apart by mistake. Guided to Orrit in the southwest. Three cords together cost more than the 21 I had. [Bought one for eight](Brace/Reed-pay.png). Enough to [weave a trap](Brace/Reed-weave.png) with the other two. No net sacrificed.

Tried two stretches north and one west. Needed outside knowledge to reach the outer basins. [Landed in the water](Brace/Reed-spray.png) at 2,1. Set down the [trap](Brace/Reed-before.png) to the east above the shore at 10290. Cast north. [One perch now, a slower trap](Brace/Reed-used.png) on the same stock and [no second cast](Brace/Reed-deep.png). Slept twice at Sella's. [Back too soon](Brace/Reed-early.png) at 15320. F5 Trap15320. Waited 96 turns. [A perch](Brace/Reed-wind.png) at 16280. F5 Catch16280. Quit.

Haul on Brace. [Continue](Brace/Haul-holds.png), [took one](Brace/Haul-took.png) while the shoal was still too deep. [One pair and salt](Brace/Haul-pair.png). Back to Tine, F5 Land16530. [One day option](Brace/Haul-gap.png) at the weir. Prepared two rough hafts. [Mend](Brace/Haul-stakes.png) told me which stakes I'd lose. F5 Stakes16590. Held off. [Sold both](Brace/Haul-ten.png) for ten while the gap lasted. Just two drams ahead of the extra cord and still had the fishing gear. Lost my line out of the inn and [damaged its wall](Brace/Haul-mend.png). Went back by the door. [Mended](Brace/Haul-fixed.png) from the same spot. [Kept both hatchets](Brace/Haul-kept.png), including the tempered one. F5 Mended17390.

## Give up a component

MixedHaft on Brace from Bench6995. The [old menu](BankWalk/PatchFish-bench.png) left me checking another screen to see if my stakes would go. [C north](Brace/MixedHaft-payment.png) now names one length and one rough field haft. [R](Brace/MixedHaft-brace.png) at 6995 → 7004 while well rested. [One haft left](Brace/MixedHaft-remaining.png). Slept through to the next dusk on the free bed. Back in Tine the one-length patch from 6490 [still held at 18457](Brace/MixedHaft-lapsed.png). Five turns later the perch [went round again](Brace/MixedHaft-gapagain.png). I was two timber and one stake short. The town announced it without my having to prod the weir.

TineWorks on Brace from Stakes16590. Looked in both west rooms and the inn. Used the on-screen entity receipt to identify the seated elder beside Theron in the southwest. [Kesset](Brace/TineWorks-talk.png) → [Is something wrong](Brace/TineWorks-wrong.png) → agreed. [Same materials and day limit](Brace/TineWorks-offers.png). The [Concord refused](Brace/TineWorks-cheap.png) 13 drams at 18390. No payment or delay. F5 Elder18390. Nearby [Vellin](Brace/TineWorks-needs.png) wanted four lengths. Neither the time that work buys nor where to look for timber was obvious. Replay the last sale and compare a paid contract.

## Regression checks

BraceRed seven new failures, BraceGreen 360/365 and matched BraceBase 353/358 on faef48324. Identical five failures in W2ContentTests. One Wellmeet keeper wording expectation and four Wellmeet expiry expectations (910 vs 9010) including the three loose ballast cases. Kept separate from these changes. Filter `CompatibleRepairMaterialTests|W1ContentTests|W2ContentTests|PlaceSiteTests|PlaceSiteObjectTests|SoddenPreparationTests|SoddenPreparationAdversarialTests|TineWeirNeedTests|TineWeirBenefitTests`.
