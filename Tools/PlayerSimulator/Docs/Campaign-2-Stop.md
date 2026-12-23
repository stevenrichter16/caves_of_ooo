# Campaign 2 · Starter A safety stop

**Closed.** The live protocol stopped under [the first-fault rule](Campaign-2-Astra-Implementation-Prompt.md#starter-a--one-fresh-grant-four-matched-lives). No retries, restart, reallocation or further live test. [Procedure and code history](Campaign-2-Audit.md) · [Registered comparisons](Campaign-2-Starter-A.md)

## What ran

Collection revision `2421d45b60bf9b5baab4794ee4cf021cdf47cb8b`, game `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d`. One enrollment, two preflights in separate processes, pilot, isolation and the beginning of setup. No intervening code changes. The first process renewed the existing simulator connection, the second reused it. Both discovered `gpt-6.3-astra`. Zero browser launches and zero inference attempts for those checks. Steven confirmed disabled credits and an app cap at most 10%. The precise cap and consumption remain unknown.

One successful two-image **synthetic** compatibility request. Enter was returned and never dispatched. 3,028 input tokens and 17 output tokens, 3,045 total. One request spent, 498 unfilled, zero outstanding, zero remaining, $0 API spend and no additional credits. No game view reached the model. This measures compatibility alone.

| Unit | Products built | Scripted launches | Delivered taps or chords | Disposition |
|---|---:|---:|---:|---|
| Isolation | 2 | 5 | 10 | Five alternating launches including three cold resumes. Verified before removal |
| Starting saves | 2 | 2 | 20 | Two separate arranged origins. Verified before removal |
| First copies | 5 | 5 | 27 | Five eligible scripted witnesses. Verified before removal |
| Second copies | 5 | 2 | 8 | Five intact binaries. First run sealed. Second run terminated normally but failed the sibling check. Three products never launched |
| Total | 14 | 14 | 65 | No autonomous game action |

## Failed condition

[The launcher](../campaign2/engine.py#L265-L267) compared every other registered private domain and preference file after the second world copy closed. The sibling comparison failed. [The owner controller](../campaign2/owner.py) recorded an infrastructure halt and closed the assignment ledger. No further operation was sent. There was no user stop flag. A false `stopped` flag means no stop file, while `closed` and `remaining` determine authority.

The earlier copy's private application support tree, including its saves, still matches its pre-launch hash at reinspection. Its preference file exists with different bytes. Only its earlier hash is available. The first process exited at 15:51:40.207 UTC and the first assignment sealed at 15:51:40.231. The next process started at 15:51:40.479. The first preferences file has modification time 15:51:43.741, about 3.51 s after the first seal. The second process exited at 15:51:52.410. Its own preference file has modification time 15:51:53.736, after the 15:51:52.427 grant closure. A delayed write is plausible. The writer, exact previous values and any intermediate change are unknown. This does not clear the isolation failure.

The ordinary commands `python3 -I -B run_campaign2.py verify --study starter-a --offline` and `python3 -I -B run_campaign2.py report --study starter-a --offline` both returned 1. The open export fails the complete-retirement condition. Preserve the missing final assignment seal, pre-existing study journals, preference domains and all disputed artifacts. Never supply a synthetic exit or retire a disputed export to obtain a pass.

Reinspection verified the previous three unit seals, rebuilt the pilot, checked the last export's 16 inventoried items, checked each retained binary against 2,146 source entries and replayed both surviving second-copy input streams through quit. This is a partial recovery of evidence. The last run's tree can be anchored only **after** the stop. No claim about its missing terminal seal is possible. The observed private storage is about 7.96 GiB. Preserve evidence over meeting the 6 GiB target.

## Read-only replay of the stop

From `Tools/PlayerSimulator` on the recording Mac, run these checks serially. The registration check also verifies the prior archives. The standard verifier will continue to reject an incomplete study.

```sh
. .local/astra-auth/bin/activate
python3 -I -B run_campaign2.py status --study starter-a --offline
python3 -I -B Review/starter-a.py verify --offline
python3 -I -B Review/starter-a.py report --offline
python3 -I -B Review/starter-a.py survey --offline
python3 -B -m unittest discover -s tests -p 'test_campaign2_stop*.py'
```

The [interrupted-record reader](../Review/stop_audit.py) uses the same locks and read-only guard. Its `whole_study_verified` value is always false. It checks the original pilot, journals, all three retired exports, the intact fourth export, each pre-key sample, all 110 batches including setup and shutdown, 65 taps or chords and 69 constituent key presses. It rejects a manufactured terminal record, substituted frame, out-of-order timestamps and missing or changed inventories. Both verify and report reproduced `d628005ca4427a8703aae0380a6322e0aebd7563cb16b8a783bb535fe37282b6`. The survey additionally checks the current registered private domains without reading preference values. It is time dependent. All nine setup save trees still matched their source snapshots. Six had at least one later sibling comparison. All six support directories agreed and five of six preference files agreed. The two positive offsets after process exit were 3.534 and 1.326 seconds, both in the final group. A zero-exposure domain is unscorable for sibling drift.

The synthetic operation took 3.463 s for the measured request interval, 3.554 s including decision preparation. Model, reasoning effort, service tier, storage flag and format echoes agreed. The input echo was unavailable. Cached and cache-write counts were both zero for this pilot. Neither future cache behavior nor playtime can be inferred.

### Measuring a key

The [driver](../BuildOnly/SimulatorDriver.cs#L339-L354) records a last image, queues the state, yields a frame, samples key-down, then checks release after another frame. The confirmation delay can include processing the command. Of 55 scripted non-isolation taps, the seven Continue presses had median 2.456 s from queue to sampled key-down, against 0.009 s for the other 48. Do not treat the entire tail as a stale decision interval. The diagnostic script controls the opening frame and uses no model latency.

| Unity interval in seconds | Median | Nearest-rank p90 |
|---|---:|---:|
| Previous capture to confirmed down | 0.1328 | 2.5278 |
| Previous capture to last sample | 0.0999 | 0.1228 |
| Confirmed down to result | 0.1453 | 0.4043 |
| Last sample to queue | 0.0203 | 0.0220 |
| Last sample to confirmed down | 0.0312 | 2.4204 |
| Confirmed down to confirmed release | 0.0086 | 0.0792 |
| Queue to confirmed down | 0.0122 | 2.4016 |
| Settlement | 0.1317 | 0.3265 |
| Previous capture to queue | 0.1203 | 0.1437 |

### Storage

One volume. Initial available 205.154 GiB with 0.048 GiB charged for the existing app environment. 568 samples, minimum free 193.975 GiB, peak 7.961 GiB. All samples passed the peak, floor and shutdown margin checks. Target retained **failed**. Last controller sample 7.961 GiB. Subsequent private survey 8,548,393,704 bytes, 7.961 GiB. Quantities below are GiB. Actual free-space changes include unrelated activity and filesystem sharing.

| Group | Built | Free then | After retirement | Free then | Free change |
|---|---:|---:|---:|---:|---:|
| Isolation | 6.727 | 199.021 | 0.092 | 204.601 | 5.580 |
| Parents | 6.768 | 196.319 | 0.133 | 201.905 | 5.586 |
| First witnesses | 7.887 | 194.596 | 0.188 | 201.061 | 6.466 |
| Second witnesses | 7.949 | 194.002 | Retained | Unavailable | Unavailable |

36 manifest items were removed after verification with a combined listed size of 19.990 GiB. The final 16 remain, with no staging attempted. Survey bytes by category were 8,459,366,240 in export directories including evidence, 51,298,280 environment, 33,460,864 protected domains, 4,255,968 records, 12,288 leases and 64 empty quarantine directory. Never delete a missing or disputed receipt to make this fit.

## Local playback of the surviving controls

On the recording Mac open the private **visible.html** in the separate `c2-a-review` folder first. Keep your own notes elsewhere. Assignment text is hidden in this page. A reader inspecting local link paths may infer the script. All actions were scripted. No character motive is implied. The builder knows the setup and past results. Independent visible review remains open.

There are 14 scripts with 82 steps. Step numbers include passive transitions between the initial capture and quit. Each step shows the view before and after the command. “No key” can include an arranged change. The private **joined.html** then includes raw screens, last pre-key images, receipts, state labels and the synthetic pilot. Step 1 is batch 2. The interrupted assignment is marked unsealed on every card. No original evidence store was modified.

```sh
python3 -I -B Review/starter-a.py pages --offline
node Review/replay-campaign2.cjs --stop-index
```

Both indices, 38 informed observations and the seal occupy 131,522 logical bytes outside the study root. They point to existing images. No image copies or video. The offline verifier rebuilt all four files and checked the seal `0f17e1f1e6cbfb680bb4ef64660d8e0beee64400e36b3b3e88e5420092f328c9`. The browser-independent navigation test resolved 164 visible and 395 joined links, checked the actual end of every recording and verified that no detail survives an invalid step.

For provenance only, the one-time writer used `python3 -I -B Review/starter-a.py first --offline --new-output c2-a-review`, followed by the matching `join` command with the informed reading on standard input. It seals the reading before joining. Never recreate these files, overwrite observations or use this as evidence of an independent pass.

## Exploratory screen checks after the reading

`python3 -I -B Review/starter-a.py screen --offline` reproduced `6dc842b9351dbe4692184b6d52bed06e1426f5db16684d4ef2b12910f7e68f81`. These are scripted projections computed offline. No model saw them.

* **Exact matching failed separately.** Aligned captures agree in both worlds. At exposure, 65 pixels differ in the wet direction view and 264 in the dry pickup view. Only raw and normalized image hashes differ in the signatures at those steps. The first suffix action matches in both. The dry return from details differs by 272 pixels. Its second copy lacks its final assignment seal. Local differences appear near the water. Rain alone cannot explain a discrepancy with no rain. Independently animated foreground tiles are a candidate cause. Preserve every exact-image check.
* **The direction log outlives its control.** In `test-a-w1` at steps 3, 4 and 5, C, Numpad7 and Escape enter direction selection, the well-keeper menu and ordinary movement. The message persists throughout. The lower-right region from (934,610) to (1280,800) is pixel-identical before the menu and after cancellation. The guide area differs by 13,806 pixels and Focus by 1,357. Scripted escape and navigation are working counterexamples to a claim of unusability. An optional current-mode marker in a separate mock could distinguish the states without removing history. Keeping the existing UI is reasonable until an uncoached test shows a misread.
* **A moving target.** At `test-a-neighbor` 4 and 8 the same diagonal opens the well-keeper then grass after arranged relocation. Chat disappears. Pour remains. Inventory and four measures in the flask do not change. No obsolete shortcut or actual pour was attempted. In `test-a-conversation` 5–6, five options are visible at glyph 37 of 90 and Escape is handled at glyph 43, returning to normal. This is a successful withdrawal, with no evidence of a timed confirmation error here.
* **The presentation rules have limits.** Both direction copies put native detail on 56,620 of 65,740 log pixels and none of the measured Focus and guide regions on a hypothetical limited first view. Both pickup copies favor the right panels too. This measures placement, not legibility. Applied to the 28 non-boot presses on seven linked witness scripts, the frozen interruption rule triggers on all 25 input mode changes and none of three pickup row changes. `test-a-list` 4–6 switches between dried meat and tonic, leaving five items. Each move changes 35 thresholded preview pixels and two dense cells, below 48 and three. These are three linked movements with no committed action. F1 in `test-a-w2` 4 opens dried meat details and Escape returns to the same list and selection. Preserve this inspection path. No person or agent mistake is established.
