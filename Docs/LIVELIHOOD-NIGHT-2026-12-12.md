# Livelihood night, 2026-12-12: running handoff

Session start 2026-12-12T03:17:32Z, deadline 11:17:32Z. Base `5935560d3`; nothing had landed since.

## How the game was played

- Build: `/Users/steven/coo-builds/livelihood-2026-12-12/CavesOfOoo.app`, own company and product name, so its saves are in
  `~/Library/Application Support/CavesOfOooPlaytests/Caves of Ooo Livelihood Night`. The owner's saves were not opened.
- Every Unity player on this Mac currently hangs at startup, last night's build included. Cause: a synthetic gamepad
  (`AppleGCSyntheticDevice`, "GamePad-1") whose first client is the open Editor (pid 2477); `IOHIDManagerSetDeviceMatchingMultiple`
  blocks in the kernel on it. The test build is launched with a small interpose library that skips that one call.
  The batchmode test Editor hangs the same way without `-nographics` and is launched with the same library.
- Keys: **not OS-level input.** Computer-use could not see the window (stuck processes share the bundle id). Keys are queued
  into the Unity Input System inside the build and go through the game's own `InputHandler` and menus. The "real input"
  acceptance item stays open.
- Verified this way: choose a starting build (Classic), move, open the pack, open an item's action list, F5 save, quit,
  relaunch, `[C]` Continue at the same cell, tick and purse.

## Fishing trip 1 (guided run: I knew the allotment, the pond and the loading post from last night's tests)

Ordinary new Classic character, 50 drams, start `Overworld.11.10.0`.

| tick | what happened |
|---|---|
| 40-320 | world map to the allotment (2,6) |
| 570 | read the allotment notice: "The tilled rows grow knotflax for cord". Nothing about traps or fish. |
| 580-590 | knotflax crop "gather into pack" gave 2 cord + 1 seed; late knotflax stand gave the third cord |
| 600 | cord's action list, row k: "weave fish trap 3 knotflax cord". Woven fish trap in the pack. |
| 600 | **first confusing interaction:** set down is "unavailable (Nothing can be set down in this country)" at the allotment. The trap's text says "beside fishable water, such as a cascade basin" but nothing says where one is. |
| 710-720 | one world cell north (2,5): pond in sight of the arrival cell. Set down; examine reads "Holds 0 fish. The pond looks full of fish. The next fish is due around Dawn." |
| 780-1340 | chose to use the wait to find a buyer in Morrowfast. **First clue that names a buyer:** Sella Kettle's menu row "book a pickup for lake perch (Unavailable): Put one tradeable stack of up to 3 lake perch in your installed camp box on the loading verge." Her chat says nothing about fish. |
| 1400 | back at the pond. Arrival line: "You keep here: woven fish trap." It does not say a fish is waiting. |
| 1410 | "take the fish (1)": "You lift the weir and take 1 fish." (it is a woven trap, not a weir) |
| 1700 | Sella, examine: "You carry 1 lake perch: 1 drams over the counter, up to 5 delivered." Her menu does not say where to hand it over. |
| 1970-1980 | west bridge loading point: "send 1 lake perch to Sella Kettle (5 drams)". "Mira Reed collects here. About 9 steps to pickup, 30 loaded. Buyer pays the 6-dram fare." Log: "Sella Kettle books the porter and sets aside 5 drams for the sale." |
| 2250 | Sella's menu: "Mira Reed is carrying 1 lake perch to Sella Kettle. Payment held: 5 drams. Ready after delivery." |
| 2450 | "Sella Kettle receives the lake perch. Your payment is ready." "Sella Kettle cooks 1 lake perch over The Second Bowl outside stove." Collect: purse 50 -> 55. |

Receipt: 1 lake perch, buyer Sella Kettle, 5 drams to the player, 6-dram fare paid by the buyer, counter price would have been 1.

What I chose and why: the delivery, because the examine line put 1 dram against 5. With one fish there was no real second use;
eating it or cooking it was never priced against the 5.

Problems seen in play (not yet fixed unless noted):
1. No clue leads from cord to trap to water. The cord's own action list is the only place the trap is named.
2. "Nothing can be set down in this country" at the allotment.
3. The arrival line names the kept trap and not its catch.
4. "lift the weir" for a woven trap; "1 drams".
5. Sella's rows never name the loading post; I walked there because I knew it.
6. Bumping into a counter or cask in the dark prints nothing.
7. "You keep woven fish trap: this place." printed on leaving the zone: unclear what it means.

Fixed since (see commits): 2 (a refused trap now says where it goes), 3 (either trap reports its catch on arrival), 4.
Open: 1, 5 (partly: Sella's reader now names the loading point), 6, 7.

## Timber trip (guided: I knew the hatchet seller and the camp from last night's tests)

| tick | what happened |
|---|---|
| 2590-3080 | walked to Orrit Coilstitch. A resident standing in the lane blocked the way west with no message. His menu has no trade row; trade is inside chat. "What do you sell?" names hatchet-class goods only as "a few sound blades". |
| 3080 | bought the hatchet: 35 drams, purse 55 -> 20. His shelf also has salvaged timber at 35 for 4 and a mended fish trap at 35. |
| 3370-3380 | allotment, fallen frame salvage: "dismantle for timber (4)". Log said "4 x SalvagedTimber" (blueprint name; fixed). |
| 3390-3430 | two trees beside it: "chop for timber (3)" each. 10 timber in three actions. Timber is not scarce here: 40-odd trees in this one zone. |
| 3440 | timber's action list: braced pump intake 1, camp box 4, guard frame 3, wooden chest 6, hoe 2, haft 1. Made a camp box (4). Log: "You prepare 4 salvaged timber." It does not say what was made. 6 lengths left for the camp. |
| 3480 | pond: "You keep here: woven fish trap." (old build; the fixed line adds the catch) |
| 3480-3600 | pond again (new build): "As you left it: fish trap holds 2 by now." Set the camp box down beside the trap. A sky-sari (level 12, 2d8, stoop for double) dropped on the level-1 character for 40 of 40. Dead. Loaded the last save, took the 2 perch and left at once. |
| ~4000 | Drowned Ledger, arrival 39,11. Survey line at 42,15: "(out of line) ... Mend for good: oak haft 0/3, leather binding 0/1; Patch (700 turns): willow haft 0/2". Nothing on the line names timber or the quartermaster. |
| 4000-5900 | about 190 steps looking for the quartermaster. He is Harlun Rusk, inside a hall at the far east (68,6), reached through one door on its south side. His chat says nothing about timber. |
| 5900 | examine: "Wants 6 more salvaged timber (6 in all) to cut six stakes for the worst of the line ... You carry 6: 18 drams for the lot, which is all it wants." |
| 5910 | sell side: timber x6 = 18, camp box 14, perch x2 = 3; he holds 150. Sold 4 with the quantity picker: +12, purse 20 -> 32. Log read "You trade 4 salvaged timber (x6) for nothing. You receive 12 drams." (fixed). Reader: "Wants 2 more (4 of 6 set aside) ... Has taken 1 lot from travellers." |
| 5920 | F5, quit, relaunch, Continue: still "Wants 2 more salvaged timber (4 of 6 set aside)". |
| 5930 | sold the last 2: +6, purse 38. Field notes: "The camp has its six lengths...". Reader: "Six stakes cut from travellers' timber are holding the survey line for about 700 more turns. When they give, the camp will want 6 more salvaged timber; until then it pays only the counter rate." |
| 6270 | survey line: "(patched) (about 360 more turns)". 700 turns is 70 steps in play, so the stakes had half gone before I crossed the camp. The row now holds two days (fixed, in the next build). |
| 8060 | left, fished, sold in Morrowfast, came back. On arrival: "The patch stakes at the Drowned Ledger have bent with the peat. The line is out again." Line reads "(out of line)". Quartermaster: "Wants 6 more salvaged timber (6 in all) ... Travellers' salvaged timber has gone into this 1 time. Has taken 2 lots from travellers." |

The four questions, answered from the screen:

1. How much and why: six lengths, to cut six stakes for the worst of the line (his examine text; not his chat).
2. Less or more: carrying 4 he quotes 12 "and it would still want 2"; a test prints the nine-length quote (6 at the camp's price, 3 at the counter rate).
3. Where it went: the survey line itself reads "(patched)" with the time left, and the camp's field notes announce it.
4. What makes another delivery worth it: the stakes give, the line reads out again and he wants six more.

Two practical uses compared: a camp box (4 lengths) sells for 14; the same 4 lengths pay 12 at the camp's price. So the box is the better sale and the better tool, and the camp's premium (3 a length against a counter rate of about 1) only beats raw timber. The camp matters as a place to sell the lengths left over after building, not as a rival to building.

Problems found on this trip:

1. The sky-sari at the nearest pond killed a new character outright, twice, without a warning I saw. Not changed (bestiary balance is not mine to move tonight); see the final report.
2. The quartermaster is hard to find and silent in chat. The broken line now says "The camp's quartermaster buys salvaged timber to stake the worst of it." (fixed), and the timber's description names the camp. His chat is still silent, and the hall is still at the far end.
3. Timber is abundant: 10 lengths in three actions. The six-length need is a ten-minute errand, not a livelihood, unless the route is the cost.
4. The 700-turn hold (fixed: two days), the sale wording (fixed), the unnamed product (fixed).

Screenshots: `Docs/Verification/LivelihoodNight-2026-12-12/timber-trip/`.

## Fishing trip 2: the four-fish handoff (guided)

| tick | what happened |
|---|---|
| 6620 | pond: "As you left it: fish trap holds 2 by now." Took 2 (4 perch in the pack) and left on the same turn. Staying one more turn the first time was a second death by sky-sari. |
| 6870 | Sella Kettle, examine: "You carry 4 lake perch: 7 drams over the counter for all 4. One delivery takes 3: up to 15 drams, and you keep 1. Deliveries start at west bridge loading point." |
| 7160 | loading point row: "send 3 lake perch to Sella Kettle (15 drams), keep 1". Hint: "Buyer pays the 6-dram fare ... One handoff takes up to 3; the other 1 stay in your pack." (grammar fixed) |
| 7170 | "Sella Kettle books the porter and sets aside 15 drams for the sale." Pack: 1 perch. No dropping, no rearranging. |
| 7440-7640 | "Mira Reed collects the lake perch from the loading point." "Sella Kettle receives the lake perch. Your payment is ready." "Sella Kettle cooks 1 lake perch over The Second Bowl outside stove." |
| 7640 | her menu: "Sella Kettle received 3 lake perch. Payment ready: 15 drams." Collected: purse 38 -> 53. |
| 7740 | "Edden Brack takes roasted lake perch from Sella Kettle's counter." She cooks the next. |

Receipt: 3 perch by delivery 15 drams (5 each) against 7 for all 4 over the counter (under 2 each). The kept perch is worth about 2 at her counter.

Screenshots: `Docs/Verification/LivelihoodNight-2026-12-12/four-fish-handoff/`.


## Test evidence notes

- Six failures seen in tonight's wider runs also fail, the same way, with every file changed tonight put back to `5935560d3` (run `base1`, same clone, same Unity): `DensityAuthoredExamineCoverage("Campfire")`, `DensityLootCensus(20,20,7)`, `SoddenPreparationInput("valid")`, and three `SpreadLandscapeVariety` zones. They are not from tonight's work.
- `GatheredTrapExpeditionTests` (two tests) fail when `FlatPixelRainSeamTests` runs before them in the same batch: the allotment then has no knotflax to gather. They pass in a batch without it (run `h14`, 256 of 256). That is a test-order dependence, probably weather left set by the rain fixture; not fixed tonight.
- The cord's own examine text already says three coils weave a trap (`MaterialUseDescription`), so "no clue from cord to trap" in the first trip's list was wrong: the clue is there, in the item's uses.

## Verification pass: playing the fixes (build from 15faf7cc9, screenshots in `verification-pass/`)

Every fix made tonight, read back off the screen in a fresh build:

| tick | what the screen said |
|---|---|
| 8740 | survey line, out: "The survey stakes lean out of line... **The camp's quartermaster buys salvaged timber to stake the worst of it.**" The pointer had to go in the repair bill: the examine panel drops the site's own state reader while the bill shows (`ExamineDocumentBuilder`), which the first attempt missed. |
| 9150-9290 | four trees, 12 lengths. |
| 9300 | "**You prepare 4 salvaged timber: camp box.**" |
| 9980 | carrying 8, he says: "You carry 8: **6 at the camp's price and 2 at the counter rate, 20 drams in all**." His sell list agrees: timber x8 = 20. |
| 9980 | sold all 8 with [A]: purse 53 -> 73, exactly the quote. "**You sell 8 salvaged timber for 20 drams.**" (the stack label "(x8)" is gone) and the camp's announcement in the same breath. |
| 9980 | examine: "Six stakes... are holding the survey line **for about 2 more days**." (it was 700 turns, which is 70 steps) |
| 9980 | chat while staked: no ask. |
| 11050-11070 | pond: took 2 fish; a Sky-Sari stooped for 22 (18 HP left). Third visit, third stoop. |
| 11310 | carrying exactly 3: "send 3 lake perch to Sella Kettle (15 drams)" -- no "keep" clause, no leftover hint. Sent. |
| 12490 | back at the Ledger after two days away. The quartermaster, unprompted: "**Sound timber, if you're carrying any. 6 more lengths and the line gets its stakes; I'll pay what it's worth here for that much.**" |

The last line is the one that matters for the night's question. Before tonight the need existed only in his examine text; a player who talked to him learned nothing. Now the thing that is broken points at the buyer, and the buyer asks for what he is short of.

## The sky-sari, and why it is the design change I would make

Three visits to the cascade basin at (2,5), three stoops: 40, 40, 22 against a level-1 character's 40 HP. Two of them killed me. It is not chance. `UrquPressure.InGradient` makes every Stump cell within two world steps of the Felling-Site permanently Urqu-active, and `OnZoneEntered` then places a Sky-Sari (level 12, 2d8 melee, stoop at 200%) seven cells from the player on every arrival. `Receipts_TheNearestFishableShoreIsInsideTheUrquGradient` prints the three fishable waters near the opening -- (1,4), (2,5), (4,4) -- and all three are inside it. There is no fishable water near the opening that is not.

So the first livelihood the game offers a new character sends them, with no weapon worth the name, to the only shore they can reach, which is inside an authored predation zone. The loop is survivable only by taking the catch and leaving on the same turn, which I learned by dying twice.

I did not change it: the pressure around the Felling-Site is authored, and the Sky-Sari is its point. The change I would make is to give the opening one fishable water outside the gradient -- a basin a step the other way from Morrowfast -- and leave (2,5) exactly as it is, as the richer water that costs something to work. That keeps the consequence and gives the livelihood somewhere to be learned.

## What a demand row can say now (`Assets/Resources/Content/Data/PlaceDemands.json`)

Last night's rows had `Place`, `SiteId`, `StockTable`, `Wants`, `WantsName`, `Reason` and `Supplied`. Tonight's add:

| field | what it does | absent means |
|---|---|---|
| `Need` | units the place needs before it can do its own work with them; a finite need, premium-covered, then it patches its own site | a standing shortage with no end (Tine) |
| `Use` | what the units are for, in the quote: "to cut six stakes for the worst of the line" | required with `Need` |
| `Fulfilled` | announced when the need is met and the work is done | required with `Need` |
| `Standing` | the reader's line while that work holds | required with `Need` |
| `Holds` | how long the work holds, in turns; the reader counts it in days | the site's own patch length |
| `Pointer` | what the broken installation itself says about who is buying | the installation says nothing |
| `Asks` | what the keeper says when you talk to them while they are short; `{0}` is how many units are left | the keeper says nothing |

A malformed row installs nothing, so a content mistake cannot invent a premium. `Asks` is substituted by replacement, not `string.Format`, because the conversation's text property renders every frame and a stray brace would throw in it.

## A second destination: Tine's weir (the "if early" work)

The night's question has three legs. Discovery and returning later were the weak ones at
the start and both got real work. The third -- *choose between worthwhile uses for what
they gather* -- was still thin: timber had the camp box, a chest, a haft, and one buyer.

Five settlements ship a broken installation (`PlaceSites.json`): Tine's weir, Gantry's
guest-cloth, Wellmeet's pan scales, the Ledger's survey line, Cinderhold's mine pump. I
surveyed all five for a second relationship (`Receipts_WhichBrokenPlacesCouldCarryADemand`
prints each one's stage and its counters). Two were rejected:

- **Cinderhold's pump** patches with **fire clay**, and **Wellmeet's scales** with **silver
  sand**. Both materials are worth 1 dram, and the premium rule pays full local worth
  against a counter floor of 1 per unit -- so a demand on either would pay *exactly* the
  ordinary rate. A premium nobody can see is not a relationship.
- **Gantry's guest-cloth** has no patch at all, only a lasting repair. A delivery there
  would silently finish the whole job, which is the thing the brief says not to do.

The brief's other early-work branch was an easier public workshop. There is nothing there
to make easier: everything the two livelihoods need is a *pack* recipe, offered off the
material in your own inventory wherever you are standing -- `weave fish trap - 3 knotflax
cord` off the cord, `shape haft`, `make camp box`, `make wooden chest`, `make wooden hoe`
off the timber. Only the still and the forge recipes want a fixture beside you
(`PreparationRecipePart.cs:78-80`), and neither livelihood uses one. A public bench would
be a bench nobody needed.

**Tine's weir** was the one. It patches with salvaged timber -- the same material the
Ledger wants, fifteen world steps away -- and its lasting mend still takes oak hafts and
the player's own hands, so no sale can finish it.

Four lengths pay **12** at either end of the map. What differs is what happens next:

| | the Drowned Ledger | Tine |
|---|---|---|
| wants | 6 lengths for the survey line | 4 lengths for the weir |
| four lengths pay | 12 (counter rate 4) | 12 (counter rate 4) |
| after the sale | the line is staked for two days | the weir is staked for two days |
| and also | nothing else changes | **four perch at the inn fall from 20 to 7** |

That last row is the choice. Tine's inn has paid the full worth of perch since 2026-12-11
*because the weir is gapped*. Stake the weir and it is catching again, so the inn is no
longer short of fish -- you have ended your own fishing premium in that town for two days,
in exchange for 12 drams and a weir that works. When the stakes give, both come back.

Making that true needed one rule change: `PlaceDemands.Unmet` counted only a *lasting*
mend as supplied, so a patched weir would have left the inn's premium standing and the
delivery would have changed nothing in the town. A patch counts now. The adversarial test
that pinned the old rule carries the reversal and its reason in a comment, not a silent
edit.

## Playing the Tine route (screenshots in `tine-weir/`)

The second relationship, walked from the player's side in the isolated build.

| what happened | what the screen said |
|---|---|
| arrived at Tine, walked to the weir | "The fishing weir is gapped. **Tine's quartermaster buys salvaged timber to stake the gap.** Mend for good: salvaged timber 6/2, sound oak haft or rough field haft 0/2, hatchet 1/1 (kept). Patch (150 turns): salvaged timber 6/1" |
| talked to the innkeeper | "If you have perch, I'll take them. The weir's gapped and my pot's empty, so I'll pay what they're worth here while that lasts." |
| chopped two trees in the next world cell | "You harvest tree: 3 x salvaged timber" twice; six lengths, no cost but the walk |
| patched the weir myself with one length | "You wedge a plank across the worst gap. It will hold for a while." |
| walked across the village to the inn | he was short of fish again -- **the patch had already expired**: 150 turns is 15 steps, and the walk was sixty |
| found the quartermaster, at last, at 14,19 | "Sound timber, if you have it. **4 more lengths and the weir gets its stakes back**; I'll pay what it's worth here for that much." |
| his sell list, six lengths in the pack | "salvaged timber x6 -- **14**": four at the camp's price and two at the counter rate |
| sold all six | "**You sell 6 salvaged timber for 14 drams.**" Purse 73 -> 87, exactly the quote. |
| and in the same breath | "**Four lengths go in at the waterline before the tide turns: stakes driven, planks worked in between. The weir leans into the current and holds. The inn will have its own fish while it does.**" |
| talked to him again | nothing about timber. He is not short any more. |

**Three uses for the same material, in one menu.** Standing at the gapped weir with six
lengths, the player can wedge a plank in it themselves for one length, mend it for good
with two lengths and two oak hafts -- which the quartermaster sells, 22 drams each -- or
sell four to him and let the town stake it properly. The town's stakes hold two days; your
own plank holds fifteen steps. That is the shape I wanted: the cheap fix is real but poor,
the lasting fix is yours to do and costs more, and the delivery is what the place is for.

### What play cost, honestly

- **I could not find the quartermaster for about twenty-five minutes.** I swept Tine's
  north strip, its road, its waterfront and its east end before finding him in a room in
  the far south-west. The pointer tells you *who* buys; nothing tells you *where* they
  stand. That is the biggest thing play showed me tonight, and it is the next thing I
  would fix.
- **I wrote a commit saying this town had no quartermaster at all.** It does: he was in
  the one building I had not walked into, and `Receipts_WhichCountersTheseTownsAreGeneratedWith`
  shows a quartermaster in Tine and the Ledger in 10 worlds out of 10. The change that
  commit made -- a demand naming its counters best first -- is still right as robustness
  (the generator does omit tinkers and wardens), but the evidence I gave for it was wrong,
  and I am saying so here rather than leaving the claim standing.
- **I destroyed two sandstone walls in Tine.** Walking into a wall with a held direction
  attacks it, and repeated steps knock it down. Both breaches are in the played save.
- **I killed the run once, by accident, after the first successful delivery.** A stray
  Enter in a menu chose Attack on the quartermaster, an Ember Spit went off, he speared
  me, and a level-one character with 16 HP died. I loaded the last save -- which is before
  that sale -- walked back and made the delivery again properly; the second one (six
  lengths, 14 drams) is the one in the surviving save. The first one is in the screenshots
  and in the log, and I am not pretending it did not happen.

### The bearing and the silence, in play (`tine-weir/19`, `tine-weir/20`)

After the stakes went in at Tine I walked back across the village to the inn and talked to
the innkeeper. Before the delivery he had said *"If you have perch, I'll take them. The
weir's gapped and my pot's empty."* Now he says nothing about fish: the weir is catching,
so he is not short. That is the consequence of the choice, read off the screen from the
other end of the town.

Then I travelled to the Drowned Ledger, where the stakes I drove two days earlier had
given, and walked up to the survey line:

> The survey line is out of line.
> **The camp's quartermaster buys salvaged timber to stake the worst of it. They are somewhere north-east of here.**
> Mend for good: oak haft 0/3, leather binding 0/1
> Patch (700 turns): willow haft 0/2
>
> h — salvage two willow stakes · m — mend the survey line for good · p — patch the survey line for now

He is at 68,6; I was at 42,14. North-east is right. One broken thing, and from it: what
it needs, who buys it, which way they are, and two ways to do it yourself -- including
salvaging the willow for the patch on the spot.

## Going back for the catch (`sky-sari-01`, `sky-sari-02`)

Last thing I did in play: travelled back to the pond at (2,5) to empty the trap I had
woven and set two in-game days earlier. It was still there and still working -- *"You keep
here: woven fish trap. As you left it: fish trap holds 2 by now."*

I never got the fish. I arrived at 40,12 with 40 HP, well rested, at dawn. A sky-sari was
at 39,11 and a sari-snake at 41,12, standing on my trap -- not placed there by my arrival
(the first arrival starts them four and seven cells off, and says so), but left there by my
last visit, drifted to the water, which is the one place I have to stand. One step later:

> Sari... sari... The sound is clear in the air.
> **sky-sari hits you in the handwear for 22 damage! (18 HP remaining)**
> sari-snake hits you in the body for 4 damage! (14 HP remaining)

I opened the map and left with 14 HP and no catch. That is the third time tonight a
sky-sari has met me at a fishable shore -- twice fatally earlier -- and it is the single
most important design change I would make after playing: **the opening has no fishable
water outside the Urqu gradient.** All three waters near the start, (1,4), (2,5) and
(4,4), sit inside `UrquPressure.GradientRadius = 2` of the Felling-Site, so arriving at
any of them places a level-12 raptor that hits a level-1 character for twenty to forty.
The trap works. The curve works. The buyer works. The shore is a death sentence, and the
livelihood this whole night is about is gated behind a fight the character who would take
it up cannot win. The first visit is fair. It is the coming back -- which is the whole
shape of trap fishing -- that starts with the raptor already on the trap.

The fix is small and it does not touch the raptor: **put one fishable shore outside the
gradient**, and leave (2,5) exactly as it is -- the richer water, with teeth. Then the
choice is a real one, which is the point.

### Four arrivals, three deaths (`sky-sari-03`)

I went back once more, on the build that carries the new warning, to photograph it in
play. The scene was identical to the last visit, because it is the same two animals where I
last saw them: **sky-sari at 39,11, sari-snake at 41,12, standing on my trap, with me at
40,12 on arrival.** Menus are free, so I read the pile
("a pile of items, including: woven fish trap, sari-snake") without spending a turn --
and then spent one. *"sky-sari hits you in the left arm for 14 damage! You are dead."*

Four arrivals at that shore tonight, three dead characters and one escape at 14 HP. I
loaded the last save, which put me back on the shore, and left again immediately.

So the warning itself is proven by test, with its receipt printed both ways --

    Overworld.2.5.0 (hunted): Feathers on the shale and a kill picked clean: a sari hunts
                              this basin. The still water north of the shelf is outside
                              their range. | You set woven fish trap down.
    Overworld.1.2.0 (quiet):  You set woven fish trap down.

-- and **not** yet seen on screen in play, because seeing it means taking the trap up and
setting it down again, two turns on that shore, and I was not willing to spend a third
character on a screenshot. It is the one thing I built tonight that I have not played.

### A correction I owe the record

I first wrote that arriving at that basin *places* a sari on top of you. It does not, and I
should have read the code before saying so. `UrquPressure.OnZoneEntered` places the snake on
ring 4 and the sky-sari on ring 7 from your arrival cell, once per manifestation, and prints
*"The air here says sari, sari, and does not finish the word."* That is a fair opening, and
`Receipts_HowFarOffTheSariStartWhenYouFirstArrive` now pins it (36,8 four cells off; 33,5
seven cells off; the line said).

What actually happened to me is the second half: they persist, nothing re-places them, and
over a few days they end up at the water -- where the fish are, where the trap is, and where
a fisher has to stand. So the first trip is warned and the return trips are not. The
recommendation does not change; the reason for it does.

## The ten-drams-or-twenty question, settled

Last night's two documents each carry a figure for perch and they look as though they
disagree: the session log books *"send 2 lake perch to Sella Kettle (10 drams)"*, and the
report's table says *"four perch at Tine while the weir is gapped: 7 ordinary, **20**"*.

They agree. A lake perch is worth **5 drams** (`Objects.json`, Commerce Value 5), and a
shortage pays the full local worth of what it is short of. Two perch is 10, four perch is
20; the counts differ, the rate does not. The 7 is the ordinary counter rate for four fish
at 35% trade performance, which is what you get when nobody is short.

The night's own receipts print all three side by side:

    four perch at the inn, weir gapped:        20
    four lengths to the quartermaster:         12
    four perch at the inn, weir staked:         7

So there was never a conflict to resolve, only two different lot sizes written down in two
different places. It is recorded here so the next reader does not have to find that out
twice.

## Coming back to Tine two days later (`tine-weir/21`)

Last play of the night, on the final build. I travelled back to Tine and walked across it,
and partway the log said on its own:

> **The weir at Tine has gapped again. The perch are going round it.**

The stakes I paid for had held their two days. At the weir:

> **You see a fishing weir (gapped).**
> The fishing weir is gapped.
> **Tine's quartermaster buys salvaged timber to stake the gap. They are somewhere south-west of here.**
> **The inn is buying lake perch while it is gapped. They are somewhere north-east of here.**
> Mend for good: salvaged timber 0/2, sound oak haft or rough field haft 0/2, ...and 2 more (see Examine)
> m — mend the fishing weir for good · p — patch the fishing weir for now

Both bearings are correct from where I stood at 43,14: the quartermaster is at 14,19 and the
inn at 67,7. One broken thing, two livings, which way each of them is, and two ways to fix
it myself -- and a shortage that came back because the fix I bought was a temporary one, on
a clock the game started when I paid for it.

That is the night's question answered on one screen: discover, choose, come back and see.

---

## Handoff

**Read first:** [`Docs/OVERNIGHT-LIVELIHOOD-REPORT-2026-12-12.md`](OVERNIGHT-LIVELIHOOD-REPORT-2026-12-12.md)
— what I played, what the tests prove, what is committed, what is open. This file is the
working log behind it, in time order. The screenshots have their own
[index](Verification/LivelihoodNight-2026-12-12/README.md).

**The state of the tree.** `main` at this session's head, every commit pushed and confirmed
on the remote. The 87 pre-existing modified tracked files and the untracked `ArtSource`
clutter are untouched; nothing of mine is unstaged. The owner's Editor ran all night and was
never driven. The Mac app at
`/Users/steven/coo-builds/livelihood-2026-12-12/CavesOfOoo.app` is built from the delivered
commit and was launched and played after the build.

**How to verify anything here.** The clone runner, never the owner's Editor:

    /private/tmp/claude-501/s/497676767005/scratchpad/run.sh "<filter>" <name>

That scratchpad is session-local and will be cleaned up; the durable equivalents are
`Tools/CloneVerification/` (the test chain) and, new tonight, `Tools/PlayHarness/` (the
isolated build, the HID shim and the key driver that produced every screenshot). Beware the
filter: it is a regex over full test names, and an area-word filter that looks wide can miss
whole files — `TimberCampNeedTests` matches none of "Economy|Trade|Merchant|…". Name the
files you care about.

**The pre-existing failures,** so nobody rediscovers them: one order-dependent settlement
case (`FinalPipelineLeavesReciprocalTravelAndReachableEldersAndMerchants(729490642)`, passes
alone) and seven FlatPixel soil/authority cases. Both sets reproduce on `5935560d3` with
every file of mine restored.

**The next three things I would do, in order.**

1. **Put one fishable shore outside the Urqu gradient**, near the opening. Every water
   within two world steps of where a new character starts is inside it; the nearest quiet
   water is four steps north, which is four loading screens before a first livelihood pays.
   The receipt that lists them is `Receipts_HowFarToWaterThatNothingIsHuntingOver`. This is
   the one change I would make after playing, and it is world data, not code.
2. **Meal patrons in a second settlement.** Still the open item from last night:
   `SettlementMealPatronPart` is generic and attached by data, and Morrowfast is the only
   place that uses it. Tine now has a demand and a kitchen-shaped inn, which makes it the
   obvious second home — but check first that its fish have somewhere to go that the weir
   does not already close.
3. **Tine's self-patch holds 150 turns** — fifteen steps. I patched the weir by hand and it
   had failed before I had walked to the inn. I left the number alone because it balances
   against the delivery's 2400, but somebody should decide whether that is the intended
   shape or an accident.
