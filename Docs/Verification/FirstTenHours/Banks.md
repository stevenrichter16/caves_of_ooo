# A net with a string attached

[Campaign and launch](README.md) · [Earlier trip](Ice.md) · Phase 3, Journey B, still open

Banks and Drift on 4e1e98467. Assets eb98f0b89cba9e159ddd20a0af80013e1c5c4ffb and 40f16944310bd71463a3aa2064e67855b5a72f77 respectively. Guided play at 1024×640 on Dec 21, about three active minutes on Banks from 11:30 UTC and two on Drift (Hand) from 11:33. Same Duelist 212250636.

## The lead comes before the pinch

Continue Shore5110 on Banks. The [quartermaster](Banks/Banks-both.png) gives two reasons to leave the pier, and a reason to stay. [Borrowed net](Banks/Banks-net.png) and [last pinch](Banks/Banks-other.png) now suggest one another. Cast south off the boards. Look on the world map, go to Morrowfast and try the Stump northwest of it. I knew which pool paid. Checked that the [preview said cutlass](Banks/Banks-pool.png) before committing. The dive warning was my cue to leave with both fish and the last lichen. Back in Tine at [5650](Banks/Banks-clean.png) with all 41 HP. Saving the pinch for the forge feels different after seeing that bird take 34 HP. F5 CleanCatch.

At the northeast inn I tried to sell the borrowed net. [Two drams and a confirmation](Banks/Banks-loan.png) became [a refusal](Banks/Banks-risk.png). Even the [deal screen](Banks/Banks-netdeal.png) showed value on an item it wouldn't take. Nothing spent. F5 Buyer5950. The existing refusal works. Show the loan and real return value in both places. Fail if the net is still offered as money, or one I own behaves like a loan.

## The wrong oven

Hand on Drift, Continue Blade4. North five, C northeast. [Cold coals](Banks/Hand-reason.png) now tell me why I can't thaw the blade. Still holding it at 5770. Crossed town to the [inn oven](Banks/Hand-sealed.png). Only Examine. The [buyer](Banks/Hand-tell.png) gave a lead to the weir but no help with heat. Swapped my dagger back in and opened trade. [Two drams for the blade, five for the lake perch](Banks/Hand-blade.png). Both quotes at 42%, purse 250. Followed his bearing. Walked into the well before finding the [gap](Banks/Hand-gap.png) southeast of it on the waterline. One timber for a day. A buyer who sees the blade could suggest a public oven when there is a kitchen on the plan. Avoid promising live heat or describing a missing site.

## Checks

Both players built with zero errors and four warnings. No exception or assertion in either player. IceRed had three failing checks and two controls. IceGreen on Banks passed 571 of 573. Two FishTrapTests still expected the word “quiet” at empty water. Kept that cue along with the new recovery detail. Drift also adds the cold refusal. IceAgain passed 573/573 including an attempt to issue the thaw command cold and a successful hot retry. Reproduce with the [private clone](README.md) and EditMode filter `FishBlade|FishTrap|FishSpecies|FishingLivelihood|SillPerchRun|NaturalLiquidFreezeReview|StumpComposition|SaltCuredFish|RentalActions|RentalInspection|PackedLoanReturn|CastNet|KitchenShortageCycle|TineWeirNeed|PlaceDemandTests|ItemTactical|DensityItemExamineInventory|CampfireWork|GuidedLesson|MaterialField|Flourishing`.
