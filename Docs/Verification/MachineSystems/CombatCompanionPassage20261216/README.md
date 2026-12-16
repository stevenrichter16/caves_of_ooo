# Can Kesset step aside as soon as the chase ends?

December 16, 2026 · Private Mac player · GameBootstrap

Kesset Lowbank is beside the traveler, wounded and chasing a sari-snake. If Kesset agrees to stay, should I have to give the snake a turn before I can ask Kesset to move? I can already walk around, but that leaves my recruit in pursuit.

## What happened

We used the [earlier recruitment and controlled snake encounter](../CombatOrders20261216/README.md). At tick 2280, the traveler was at (37,9). Kesset was at (38,9) with 13/20 HP. The shocked snake was at (41,9) with 10 HP.

On 76d627144 I chose Stay and bumped east. The clock stayed at 2280. Kesset blocked passage without the Interact hint. The menu offered Follow but omitted Step aside and all pack options. I canceled and waited. At 2290 the snake had lost 2 HP to shock and the missing choices appeared. The same thing happened after Continue from the older save made immediately after Stay.

![Before the fix, Follow is available but Step aside and pack actions are missing.](1-before.png)

Stay already ended pursuit. The recruit still held the old target until its next action. That blocked every request requiring an available companion. Explaining a mandatory wait would keep the unnecessary cost. Allowing all requests during a live pursuit would bypass a real restriction. The fix retires the stopped hunt when Stay commits and after an older save has restored the recruitment. A rejected order changes nothing. Other duties, unrelated targets and paid attacks retain their owners. A pending strike retains its target through windup and recovery.

![After Stay, the same menu offers Step aside and gear comparisons immediately.](2-immediate.png)

![An older save opened directly onto a usable companion pack. Inspecting it cost no turn.](3-pack.png)

## Choices at the same encounter

- I clicked Stay. The bump now suggested Interact. I opened the menu, canceled, reopened it and chose Step aside. The clock stayed at 2280 until that request. At 2290 Kesset was at (39,8). At 2300 I stood on the vacated (38,9). The snake had 6 HP and Kesset still had 13. Loading the previous version's 2280 Stay save and using controller cancel, then down and confirm, gave the same result.
- From the active chase, I closed Interact and walked southeast instead. At 2290 I was at (38,10) with Kesset still pursuing at (39,9). A separate Stay followed by Follow at 2280 let me retreat west. Kesset followed without reviving the previous chase.
- From the same earlier 2270 recruitment I compared Follow and Stay without the controlled attacker. A keyboard request and a mouse request each moved Kesset north one space to (37,7). I entered (37,8) with the respective order intact.
- With seven supplied water puddles on the open neighboring squares, Kesset could still show the pack. The bump and menu offered no move. Cancel kept tick 2280 and the recruit's position.

![The traveler enters the square Kesset vacated. Kesset stays northeast of the traveler.](4-through.png)

- A separate 2300 contact started with Kesset bleeding at 11 HP and a response due against the adjacent snake. Moving aside to (38,7) still left the snake within reach. Kesset lost 2 HP to bleeding, missed the snake and took 2 more damage. The next response still belonged to that attacker at 2310.

![Kesset steps aside, tries to defend and takes another hit, ending at 7 HP.](5-danger.png)

A clear landing can still be dangerous. The request makes room. It never promises protection. The practical lesson is to recheck the very next input after a free order, before advancing the clock.

## Checks and limits

- Final pre-fix comparison had 89 passes and four expected failures. An early test omitted a recovery turn and another omitted visible ground. The corrected controls used the normal turn sequence and first proved the available actions. After the fix 135 focused checks passed. The expanded selection passed 759 of 759, including those focused checks. No full regression claim.
- Four fresh Continue checks compared the immediate passage, old-save controller passage, wet refusal and ongoing contact. The compared fields included positions, clock, HP, pursuit, order, attacker reference, carried items, volumes and equipment. A separate isolated traveler retained tick 24337, 11/43 HP, 32 pack entries, equipment and the three tempered effects. Four production file hashes matched. No save format change.
- Independent design review distinguished staying put from an anchor and clear ground from enemy safety. Source review checked rollback, load ordering and committed attacks. Recorded gameplay review checked the missing and restored action, timing, alternate walk, standing order, blocked landing and active defense.
- Apple M5, Unity 6000.3.4f1. One private verification player, virtual keyboard, mouse and gamepad. No performance benchmark, Intel run or public build. Only Kesset was played. This check does not establish every terrain arrangement or long-distance companion navigation. A target with no corresponding hunt is intentionally retained.
- Local records are in ~/coo-verification/runs/CombatCompanionPassage20261216. See live-chase, live-loaded, play-live, controller, pack, play-wet, play-follow, play-stay, play-apart, play-change, play-defend, the four match.json files and verified-traveler-save-compatibility.json. The first controller script stopped on a keyboard shortcut lookup after switching input. The completed controller run used the gamepad row directly.
