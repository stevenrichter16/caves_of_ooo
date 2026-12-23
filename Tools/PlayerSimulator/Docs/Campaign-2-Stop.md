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
