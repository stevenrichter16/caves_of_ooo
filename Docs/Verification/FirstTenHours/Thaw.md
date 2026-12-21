# The price of a plank

[Campaign and launch](README.md) · [The frozen blade and first catch](Ice.md) · [Before the counter changes](Banks.md)

Loan, 2d64f4c44 with Assets 8461c2703c101ff9d76bd6a5cbcb808cef40ea44. Private standalone, ordinary keyboard bridge, 1024×640. Same Duelist 212250636. Dec 21, about seven active minutes on Loan from 11:41 UTC, another minute on Quench from 11:50 and three across Thaw, Cash and PatchFish from 11:52. Guided travel, comparisons and forge use. Explored the cave, pan and market on foot. No forced rolls or changes to the saves.

## A common fork

Thaw from Blade4. C east at the inn. [Vellin's directions](Thaw/Thaw-lead.png) take the ice out of my hand. One west and four south on the map, then northwest in the kitchen. [Thaw while holding it](Thaw/Thaw-oven.png). F5 **Thaw6330** before pressing A. The weir is still gapped. My only cutlass is a frozen weapon. My other catch is one fresh lake perch. At 6340 my [left hand was empty](Thaw/Thaw-freed.png) and there was [one of each](Thaw/Thaw-lot.png).

Returned via the same route on three copies. World map, three north and one northeast, enter Tine, south and three southeast. C east. Vellin Reedfall at 66,7 in all three. Same 4 HP, tick **6760**, 42% performance, 15 drams against his 250 at the quote. Sidestepped a child on the last approach.

| Choice | Cutlass | Lake | What actually happened |
|---|---:|---:|---|
| Thaw, cook one, [leave the gap](Thaw/Thaw-cookback.png) | [2](Thaw/Thaw-dish.png) | 5 | Ate the roast at the counter, [4 HP to 8](Thaw/Thaw-meal.png) |
| Thaw, [wait a turn at the gap](Thaw/Cash-gap.png) | [5](Thaw/Cash-premium.png) | 5 | [Sold one](Thaw/Cash-sold.png), 15 → 20, 250 → 245. It appeared on his shelf at 12. [Empty main hand](Thaw/Cash-empty.png), lake perch retained. F5 Paid6760 |
| Thaw, [patch](Thaw/PatchFish-bill.png) before quoting | [2](Thaw/PatchFish-base.png) | 2 | [One timber, one day](Thaw/PatchFish-patch.png). [Changed greeting](Thaw/PatchFish-supply.png). [Sold one](Thaw/PatchFish-rate.png), 15 → 17, 250 → 248. [Room for ten](Thaw/PatchFish-bed.png), 41 HP and 7 drams. F5 Patch6490 before trade and Patched6820 after rest |

[The blade](Banks/Hand-blade.png) also quoted at 2 while gapped, earlier at 6140. The ordinary quote floors the adjusted lot value after performance and faction terms, with a unit minimum up to worth. A shortage raises this to local worth up to the buyer's cash. His purse never bound these offers. PlaceDemandTests covers thin purses separately. Fixing the weir cost me a plank and **six potential drams** across the two fish. At four HP the room was worth more than either meal. The self-interested order is to sell first. The roast bought healing without a visit to town.

## The net came back somewhere else

Loan from Buyer5950. [On loan](Thaw/Loan-marked.png) in the shop and [on F1](Thaw/Loan-detail.png). [Enter](Thaw/Loan-veto.png), then D, [Enter, Right, All](Thaw/Loan-compose.png). Could still mark both fish. [The net left that 10-dram offer intact](Thaw/Loan-both.png). Still 5950. Walked away with the pair.

No lead on where to get the salt. Tried the stairs west of the well. The [white marks](Thaw/Loan-vein.png) were frost vents. A glowmaw took 11 HP from above. [Flurry](Thaw/Loan-glow.png) drove it away with [one HP](Thaw/Loan-bleed.png). Found a bone cache and went back upstairs. Used prior knowledge to choose Wellmeet. F5 Wellmeet7350. The [pan was empty but crusted](Thaw/Loan-pan.png). Killed a gnome there. During my search Nyla Vex died fighting another. Could hear the fight in the log but couldn't see her. Tried the next stretch south. [A hound and a buried lurker](Thaw/Loan-hound.png) took more than my tonic healed. [Escaped bleeding, last pulp at 6 HP](Thaw/Loan-safe.png). Drank a second tonic. Returned to the tent east of the pan with layout help. Fought off two more gnomes. Misread the hotkey and gave my spare leather cap to the quartermaster. It went straight on.

[Elveth](Thaw/Loan-q.png) took the [loan](Thaw/Loan-repay.png), [returned 1 Ink](Thaw/Loan-paid.png) to make 48 and had a [net on the shelf](Thaw/Loan-barter.png). Kept my 15 drams. Price 19 in goods. The single meat showed 2. The full lot rounded to 8. [Three meats, one spare hatchet and two gladroots](Thaw/Loan-roots.png) came to 19. [One pale-salt](Thaw/Loan-settle.png). This is costly if you're traveling just for salt. I gave up more food than I made. I'd save a loose measure from a cave or take the money next time.

[Exact mixed pair](Thaw/Loan-mixed.png) + salt → [one pound in one action](Thaw/Loan-cure.png) without fire. [3d4+1](Thaw/Loan-ration.png). F5 Salt8650 in the tent. [Ate back at Tine](Thaw/Loan-returnhome.png), 26 → 35. Pressed the last pinch into a tonic flask. [Two coats of cold-proofing and nothing the forge would take](Thaw/Loan-liquid.png).

Quench from Salt8650. [Frost brew](Thaw/Quench-choice.png) instead. Space on the lichen, [one empty flask](Thaw/Quench-dose.png), Enter. The field brew took no clock time. Returned to Tine, C toward the forge by the well. Picked the coating and my remaining hatchet. [Bare Quench row](Thaw/Quench-preview.png), [commit](Thaw/Quench-work.png), still 8860. [40% freeze on damage](Thaw/Quench-tempered.png). F5 Axe8860 with meal, one hatchet and all four timbers.

## Checks and remaining work

LoanRed reproduced four failures. LoanGreen passed 417/417. HearthRed reproduced missing directions. BladeGreen passed 830/830 including trade, guidance, fishing, hearth and settlement regression coverage. Overlapping EditMode checks. Filter for the latter `FishBlade|FishTrap|FishSpecies|FishingLivelihood|SillPerchRun|NaturalLiquidFreezeReview|StumpComposition|SaltCuredFish|RentalActions|RentalInspection|PackedLoanReturn|CastNet|KitchenShortageCycle|TineWeirNeed|PlaceDemandTests|ItemTactical|DensityItemExamineInventory|CampfireWork|GuidedLesson|MaterialField|Flourishing|RegionalGuidance|BarterScreen|TradeUI|FirstHourGuidance|TradeRental|RentalSystem|MerchantStockService`. Zero build errors and four warnings. No exceptions or assertions in the five completed players. An additional launch, Coat, stalled at Bootstrap Awake before the driver was ready. Captured a private sample, closed that process and launched Quench on the same build and saves. No evidence from the stalled process.

Keep the bad turns, voluntary retreats and expense. Give the unsalted pair a lead to barter or ore caches. Distinguish brewing from pressing before giving up the pinch. The forge should show what it will do to that particular tool before spending the coating. Fail if the predicted and actual temper differ.
