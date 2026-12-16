# Did I already empty this basket?

The woven basket at (54,22) in the Grovelands weighed two pounds on the approach and one pound after the last piece of glacier salt came out. Before this change, neither C nor Examine said the traveler had seen it empty. Reopening an empty basket went straight to the traveler's own items under Store from pack. An unfamiliar weight and a list of gear made the visit hard to interpret.

C and Examine now say **Empty when you last checked.** Opening the empty basket still offers storage immediately, with **Contents (empty)** on the other tab. The clue is a memory. An unvisited basket says nothing, and an unseen refill cannot change the message. A fresh look at the contents or putting something back replaces the old observation. If the basket is taken along, deliberately expanding it in the pack also refreshes that observation.

## On the walk

I started a private GameBootstrap player from the earlier Grovelands checkpoint at (56,17) on tick 25827. Five steps reached (55,22). I used C west, opened the basket, read the contents and backed out. The three options were to take the basket, take just the salt or leave both. Opening it and backing out kept tick 25877 and the same inventory.

Taking the salt cost one turn. At 25887 basket 83335 was empty and the existing stack 74472 held two glacier salt instead of one. An initial play assertion expected a second inventory row. The two saves showed that the game correctly merged the salt. I reran from the same start with a check on the changed stack and quantity.

I moved one step away and back. At tick 25907 a fresh Continue still showed the prior observation in both C and Examine. Opening the empty basket offered Store from pack. Storing hatchet 5013 cleared the observation and put the exact item in the basket at the same tick. A second Continue kept the hatchet there. Moving onto the same square advanced time to 25917. The other basket at (50,7) kept its venom gland and gained no marker. That control was checked in the save, without opening the second basket in play.

The images show the private player's menu layer. In the tall Store view, the capture clips the title at the top. The two storage tabs and the active item remain visible.

![The Grovelands basket holds glacier salt.](1-salt.png)
![C recalls the basket after taking the salt.](2-last-take.png)
![Examine remembers that visit after Continue.](3-return.png)
![The empty contents tab is beside Store from pack.](4-deposit.png)
![The same basket now holds the traveler's hatchet.](5-what-i-left.png)

## Boundaries

The cue uses the traveler's existing saved properties and the specific storage object's identity. No item payload, stack identity or save version changed. The game cannot reconstruct what an older traveler saw before the update. A first visit after updating establishes the memory. History never supplies an inventory of what's inside. The ordinary displayed carry weight and access rules are unchanged.

Four new cases initially failed beside 43 passing controls. An independent review found another issue when an unseen refill was inspected inside the pack. That no-transfer case failed separately and now passes. The final focused run on clone4 passed all 1,359 EditMode cases. It checks all 41 authored storage blueprints with access controls, including a separate liquid tray, plus other-observer isolation, a second chest, a hidden owner, a rejected take, a full rollback, a stale list, locked storage and a carried refill.

The private Mac build completed with four warnings. A fresh Continue of a separate copy of the original save kept tick 24337, 11/43 HP, 705 drams, 32 inventory entries and the three tracked effects. All four production save hashes matched. Ordinary keyboard input on Apple silicon. No hardware controller, Intel, performance, public package or full regression claim. Independent source and gameplay reviewers checked the final change and the recorded walk. After addressing the carried view, no material blocker remained. Evidence is in `~/coo-verification/runs/EmptyCache20261215`.

## What to reuse

When a choice can be checked for free, the friction may still be remembering which object was checked. Show a prior observation as history and reserve current inventory details for a real visit. If players read the message as a guarantee that nobody has since restocked a cache, revisit the wording.
