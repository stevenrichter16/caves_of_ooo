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

Screenshots: `Docs/Verification/LivelihoodNight-2026-12-12/timber-trip/`.
