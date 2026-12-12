# Livelihood night — 2026-12-12

Session 03:17:32Z to 09:25Z, worked straight through: six hours and seven minutes. One Unity/Git owner (this session, on the
independent clone at `/Users/steven/coo-verification/clone`); your Editor, your saves, your
preferences, your 87 modified tracked files and your earlier builds were not touched.

The question was: **can a player discover a livelihood, choose between worthwhile uses for
what they gather, and return later to see what their work changed?** This is what I can
answer tonight, separated by how I know it.

---

## 1. What I played myself

All of it in an isolated build (`/Users/steven/coo-builds/livelihood-2026-12-12/CavesOfOoo.app`)
on its own save, `Caves of Ooo Livelihood Night`, driven by keys queued into the build's own
input system. **This is not OS-level real input** — that acceptance item is still open, see
§5 — but every screen below is a screen the game drew, and every number is one it printed.
**138 screenshots** are in `Docs/Verification/LivelihoodNight-2026-12-12/`: 34 of the first
fishing trip, 17 of the four-fish handoff, 45 of the timber trip, 17 of the verification
pass over the fixes, 21 of the Tine route, and 4 of the sari. The folder has a
[README](Verification/LivelihoodNight-2026-12-12/README.md) naming the five worth opening
first.

### A fishing trip, start to finish (guided: I knew where to sell)
Gathered three knotflax cords on the Morrowfast allotment with bare hands, wove a fish trap
in the field with no station and no tool, carried it one world cell north to the cascade
basin, set it down on the shore, waited, took one lake perch, carried it back and handed it
in at the loading point. **+5 drams**, the full worth of the fish, against the ~2 a counter
would have paid.

### The four-fish handoff, end to end
Four perch to Sella's loading point: **three taken for 15 drams, one stays in the pack**,
with the screen saying so before I agreed. Mira Reed walked out and collected them, Sella
cooked, and Edden Brack sat down and ate. Four screens, four different people, one chain.

### A timber trip to the Drowned Ledger, start to finish
Bought a hatchet (35 drams), chopped four trees for ten lengths, walked to the survey camp,
read the broken line, found the quartermaster, and delivered:

| what I did | what the game said |
|---|---|
| sold 4 of my 10 lengths | **"You sell 4 salvaged timber for 12 drams."** (the camp's price, 3 each; the counter pays 1) |
| read him again | "Wants 2 more (4 of 6 set aside)" |
| quit, relaunched, Continued | the four were still set aside |
| sold 2 more | **+6 drams**, and the Field notes opened: the stakes go in along the worst of the line |
| read the line | "(patched) (about 360 more turns)" |
| left, came back two days later | "The patch stakes at the Drowned Ledger have bent with the peat" |
| and the line itself | "The survey line is out of line. The camp's quartermaster buys salvaged timber to stake the worst of it. **They are somewhere north-east of here.**" |

An eight-length sale on a six-length need quoted itself honestly: **"6 at the camp's price
and 2 at the counter rate, 20 drams in all"**, then "You sell 8 salvaged timber for 20 drams."

### The same route at Tine, which I built tonight
Tine's weir is gapped, and that one broken thing is the reason two different counters are
buying. Standing at it:

> The fishing weir is gapped.
> **Tine's quartermaster buys salvaged timber to stake the gap. They are somewhere south-east of here.**
> **The inn is buying lake perch while it is gapped.**
> Mend for good: salvaged timber 0/2, sound oak haft or rough field haft 0/2, hatchet 1/1 (kept)
> Patch (150 turns): salvaged timber 0/1

(The bearing is from where you are standing, so it is "south-east" here and "south-west"
further down: same quartermaster, different doorway.)

Three uses for the same six lengths, in one menu: wedge a plank in it yourself for one
length, mend it for good with two lengths and two hafts, or sell four to the quartermaster
and let the town stake it properly. I did the cheap one first — *"You wedge a plank across
the worst gap"* — and it had already failed by the time I had walked across the village.
Then I found the quartermaster and did it properly:

> **You sell 6 salvaged timber for 14 drams.** (four at the camp's price, two at the counter rate; purse 73 → 87)
> **Four lengths go in at the waterline before the tide turns: stakes driven, planks worked in between. The weir leans into the current and holds. The inn will have its own fish while it does.**

Two in-game days later I came back, and partway across the town the log said on its own:
**"The weir at Tine has gapped again. The perch are going round it."** At the weir, both
livings were named again, each with its own bearing -- *"Tine's quartermaster buys salvaged
timber to stake the gap. They are somewhere south-west of here. The inn is buying lake perch
while it is gapped. They are somewhere north-east of here."* -- and both bearings were right
for where I stood. That screen is `tine-weir/21`, and it is the night's question answered in
one picture: discover, choose, come back and see.

Then I walked back across the town to the inn. Before the delivery the innkeeper had said
*"If you have perch, I'll take them. The weir's gapped and my pot's empty."* Afterwards he
says nothing about fish, because he is catching his own. The quartermaster, asked again,
says nothing about timber. **That is the whole loop, read off the screen from both ends.**

### What play cost
- **Twenty-five minutes to find one keeper.** The pointer says who buys; nothing said which
  way he stood. That is why the bearing exists now.
- **A commit of mine claims Tine has no quartermaster. It is wrong** — he is in Tine in ten
  worlds out of ten, in a room in the far south-west — and the correction is in
  `Docs/LIVELIHOOD-NIGHT-2026-12-12.md`. The change that commit made is still right as
  robustness; the evidence I gave for it was not.
- **I knocked down two sandstone walls** in Tine by walking into them with a held key.
- **I killed the run twice.** A stray Enter in a menu chose Attack on the quartermaster, set
  him on fire, and he speared me; the reload cost a 13-dram delivery I then re-did. The
  second death is in §4.

---

## 2. What the automated tests prove

Every run is a batchmode EditMode run on the independent clone, never in your Editor.

| run | scope | result |
|---|---|---|
| h27 | economy, trade, fish, trap, kitchen | **2310 scheduled, 2305 passed, 0 failed** |
| h37 | the Tine work, wide | 2131 scheduled, 2125 passed, 1 failed |
| h46 | wide regression | 2169 scheduled, 2163 passed, 1 failed |
| h52 | wide regression, with the fishing and Urqu files | 2533 scheduled, 2527 passed, 1 failed |
| h56 | a wide run whose filter, I then noticed, named none of tonight's own suites | 2538 scheduled, 2532 passed, 1 failed |
| **h60** | **the final run on the delivered commit, with every suite I touched named in the filter** | **2591 scheduled, 2585 passed, 1 failed** |
| base2 | the same wide filter, every file restored to `5935560d3` | **the same 1 failure** |
| h54 / base3 | FlatPixel + fishing + expedition, mine and the baseline | 6797 and 6794 scheduled, **the same 7 failures** |

The h56 line is there on purpose. Its filter looked wide and ran 2538 cases, but not one
of them was from the files this night added -- a regex of area words that none of
`TimberCampNeedTests`, `TineWeirNeedTests`, `HarvestedCoinCreditTests` or
`RecipeResaleWorthTests` happens to match. The run that counts is h60, where the filter
names them and the five tests I most wanted to see are in its XML by name.

The one failure is `FinalPipelineLeavesReciprocalTravelAndReachableEldersAndMerchants(729490642)`,
which is **order-dependent and pre-existing** — it passes alone (h31, 4 of 4) and it fails
identically on last night's code with none of tonight's changes applied. I did not fix it and
I am not claiming it.

Receipts the tests print, which are the parts worth reading:

- **The same four lengths at either end of the map.** "Tine, weir gapped: quartermaster pays
  12 for four, counter rate 4 … and while they hold, four perch at the inn fall from 20 to
  the counter rate." "The Drowned Ledger … pays 12 for four of six, counter rate 4."
- **Staking it changes the fish price.** "four perch at the inn, weir gapped: 20 / four
  lengths to the quartermaster: 12 / four perch at the inn, weir staked: 7".
- **Where the counters are.** Ten worlds out of ten give both Tine and the Drowned Ledger a
  quartermaster, a merchant, an innkeeper, an elder, a scribe and villagers; tinkers appear in
  eight and wardens in six to nine. That is why a need now names its counters best-first
  instead of assuming one.
- **Where the fish are, and what hunts there.** Every fishable water within two world steps of
  the opening is inside the Urqu gradient; the nearest outside it are four steps north.

Four player-flow questions asked against tonight's own code (the hypothesis-driven pass, not
a re-read): reading a broken thing must not repair it (pinned), a keeper who is gone stops
being advertised (pinned), a standing shortage has no number to print into a greeting
(pinned), and **two counters carrying one need said the same line twice** (found, fixed).
An earlier one in the same style found a real money bug: two stacks of wanted goods in one
barter deal were each paid the premium against the same need (36 drams where 24 was right).

Asking the same question of the *other* ways goods reach a counter turned up one more place
the allowance could leak, and it is now closed by construction. The courier pickup path
prices a lot through `GetSellPrice`, which reads the premium, but pays through its own
deferred credit and never counts the units -- and it must not, because the carrier can die
on the road and the buyer is refunded, so units counted at the handoff would stake a weir
with timber that never arrived. Nothing ships in that shape (the two courier buyers take
lake perch at Morrowfast and fire-moss at Cinderhold, and neither place states a need), and
a scan of every authored place now fails if a counter ever both books a courier and holds a
finite need. The next person to give a quartermaster a porter has to decide where the units
count instead of finding out from a purse.

---

## 3. What is committed

46 commits, `5935560d3..65f4b690f`, all on `origin/main`, each pushed and verified against
the remote. Explicit paths, `.meta` files for new tests, no force. Your 87 modified tracked
files and 6592 untracked ones are exactly as I found them; nothing of mine is left unstaged.

**The first trip's problems (§2 of the brief)**
- `53401e4a1` the loading point takes what one handoff holds and says what stays
- `fe17c4ed9` a harvested coin is credited as currency, once
- `8f48caad2` browsing recipes builds nothing; base worth is not a shop price
- `b8a185f33` a meal patron who cannot be served gives up, resumes their day, and tries again
- `76da4e559` a woven trap reads like a bought one; the full-pack evidence corrected

**The regional relationship (§3)**
- `3305e5727` the survey camp wants six lengths, stakes its line, wants more when they give
- `ef3615ae8` what the timber trip showed in play (how much it holds, the split quote, grammar)
- `c63ee18ed` / `6625b3d0f` / `509ea180a` the broken thing names who buys for it, in all three places it is read
- `8833573d1` two stacks in one deal share the one need
- `2675d6c69` a whole-stack sale reads like a part-stack sale
- `15faf7cc9` a keeper who is short says so when you talk to them
- `a96a0acbc` an authored ask with a brace in it must not throw in the conversation
- `9593a61e8` Tine's weir wants the same timber, and staking it stops the inn paying for fish
- `42d009049` a town's need belongs to the town, not to a counter it may not have
- `d52483f8d` the broken thing says which way its buyer is
- `989a012d6` one broken thing, every living it is making
- `c2ad56112` four questions about tonight's own code, one of them a bug

**The fishing shore (§4, and the night's finding)**
- `0b4d0a9ae` where the opening's fishable water sits, and what hunts there
- `5da9a97c0` the shore says what hunts it, and where the quiet water is
- `5ae77b871` the world map says which of your things are standing in sari country
- `0da3c7bdc` the arrival is fair; it is the coming back that is not (a correction of mine)
- `ffb99f037` the expedition starts at its own hour of its own day (the flake, fixed)
- `696b4ee01` / `212338e0e` EC8 written up in `Docs/ECONOMY-SYSTEM.md`, where the other EC
  sections live

**Closing the night (the cold-eye pass, after the tests were green)**
- `77290501a` the sale that missed the premium says which need is already met
- `77d8fbd44` a courier and a finite need must never sit on the same counter
- `3d2c249b8` `Tools/PlayHarness/`: how tonight's play evidence was actually made
- plus twelve documentation commits carrying 138 screenshots, their index, and a handoff

**Build:** `/Users/steven/coo-builds/livelihood-2026-12-12/CavesOfOoo.app` (350 MB), built
from the delivered commit `212338e0e`, 0 errors / 4 warnings, and then played: launched
fresh, Continued into the save at Tine, and read the gapped weir's two buyers off the
screen (`tine-weir/21`). It carries its own company and product name, so its saves and
preferences are its own and yours were never opened.

---

## 4. The one design change I would make

**Put one fishable shore outside the Urqu gradient, and leave the cascade basin exactly as it is.**

Four times tonight I arrived at that basin. The first arrival is fair -- the snake starts
four cells off, the sky-sari seven, and the air says *"sari, sari, and does not finish the
word"*. But nothing re-places them afterwards, and where they drift to is the water, which
is the one place a fisher has to stand. Every return began with a level-12 sky-sari one cell
diagonally away and a sari-snake on my trap. It killed the character three times and took 22
of 40 HP the fourth, and I left without the catch the trap had been filling the whole time I
was away.

(I first wrote that the arrival *places* them on top of you. That was wrong, I caught it by
reading the code afterwards, and `Receipts_HowFarOffTheSariStartWhenYouFirstArrive` now pins
what it really does.)

Nothing in that is a bug. The raptor is doing what it is for. But the entire livelihood this
night is about — weave a trap, find a shore, **come back for the catch**, sell it — puts the
coming back in the one place the hunters have settled, and **all three waters a new character
can reach are inside the same gradient.** The trap works. The curve works. The buyers work. The
shore is a death sentence.

The fix is small and does not touch the raptor: one fishable water four steps out already
exists outside the gradient (`Overworld.1.2.0`, `5.2.0`). Make one of them reachable as the
ordinary first shore, and the basin becomes what it should be — the richer water, with teeth.

Tonight I did the two halves of that which need no world change. **The world map now says
which of your things are standing in sari country** -- played, this one:

> You keep woven fish trap: 1 west, 1 north of here. As you left it: fish trap holds 2 by
> now. **Sari country.**

read off the map screen before travelling, which is where the decision actually is. And
**the shore says what hunts it.** Setting a trap down on hunted water reads *"Feathers on the shale and a kill picked
clean: a sari hunts this basin. The still water north of the shelf is outside their range."*
and says nothing at all on quiet water. In fairness to the raptor: the character had two
healing tonics in the pack the whole time and I never drank one.

---

## 5. What remains open

- **Real OS-level input was never available.** The synthetic gamepad your Editor holds wedges
  every Unity player and batchmode Editor on this machine until `DYLD_INSERT_LIBRARIES` masks
  HID; with that mask the build runs, but the keys I send are queued into its input system,
  not pressed on the keyboard. Everything above was played through that queue. No clip.
- **The hunted-water set-down line is the one thing I built tonight that I have not seen in
  play** (the map's "Sari country." I did see, and it is screenshotted) —
  seeing it means taking the trap up and setting it down again, two turns on that shore, and
  I was not willing to spend a third character on a screenshot. It is proven by test with the
  receipt printed both ways.
- **Tine's self-patch holds 150 turns — fifteen steps.** I patched the weir and it had failed
  before I had walked to the inn. I left it alone rather than change a number that balances
  against the delivery; it is your call whether that is the intended shape.
- **The 10-vs-20 perch figure from last night is settled, and was never a conflict**: a
  perch is worth 5, so two perch booked to Sella is 10 and four perch at Tine's short inn
  is 20. The 7 is the ordinary counter rate for four fish when nobody is short. Written up
  in the night's notes so the next reader does not have to find it out twice.
- **Pre-existing failures I did not fix and am not hiding:** one order-dependent settlement
  test (`FinalPipeline…(729490642)`), and seven FlatPixel soil/authority tests. Both sets
  reproduce exactly on `5935560d3` with every file of mine restored (runs base2 and base3),
  so none of them are tonight's.
- The expedition receipts' **test-order pollution is fixed**: the rain-seam presentation
  tests advance the world clock about sixteen days to photograph dormant knotflax, and a
  dormant allotment has no cord in it, so the expedition failed after them and passed alone.
  The expedition now pins its own hour of its own day.
- **Unkillable processes:** six Unity processes are stuck in uninterruptible state from before
  the HID mask (pids 30889, 31259, 31894, 32798, 33529, 37137). Only a reboot, or your Editor
  releasing that gamepad, clears them.
- The played save has two sandstone walls knocked out of a Tine building and one very annoyed
  quartermaster who has forgiven me.

---

## 6. Time

Started 03:17:32Z, finished 09:25Z: **six hours and seven minutes, worked straight through**,
against an eight-hour window. I stopped when the brief was delivered and the last thing left
on my list was a world-data change I would rather you made than I did — the fishable shore in
§4 — not because the clock ran out. No idle waiting: the gaps are
clone test runs — 58 of them, three to fifteen minutes each — and twelve isolated builds.
203 screenshots were taken; 138 of them are in the repository, with an index.

The harness that produced all of it is now committed too, at
[`Tools/PlayHarness/`](../Tools/PlayHarness/README.md): the HID shim that lets a second
Unity process start at all while your Editor holds its synthetic gamepad, the clone build
script, the key driver, and the traps worth knowing before the next session spends a
character finding them.
