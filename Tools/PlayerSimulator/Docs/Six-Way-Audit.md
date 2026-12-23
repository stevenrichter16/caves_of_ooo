# Six-way follow-up · reproduction and audit

All eight assignments are closed. Start with the visible recordings before reading the [behavioral findings](Six-Way-Findings.md). The sanitized tables below explain costs and integrity. Keep local assignments, raw responses, images and paths private.

## Reproduce without a model or game

Use Python 3.12 and the [installed environment](../README.md#install-and-verify-offline) in `Tools/PlayerSimulator`. No credential is needed for offline review. The first two checks work on the repository alone. An optional interface check with Node uses `node Review/replay-ui.cjs` on synthetic data. The others require the unchanged stores on the recording Mac. All review output stays local. Read only. Do not enroll, launch, submit, grade or reseal anything for an independent review.

```sh
sh Review/offline.sh
python3 -I -B run_six.py dry
sh Review/offline.sh --recordings
python3 -I -B run_six.py visible
# Finish your own visible-only pass before opening measurements or result tables.
python3 -I -B run_six.py verify
python3 -I -B run_six.py choices
python3 -I -B run_six.py grades
python3 -I -B run_six.py compare
python3 -I -B run_six.py meters
```

The [original execution sequence](Six-Way-Protocol.md#execution-and-recovery), [credential refresh](Six-Way-Protocol.md#environment-refresh-and-counting-clarification) and [priority checkpoint](Six-Way-Protocol.md#operator-requested-pause-between-local-worlds) give the one-time live, continuation and retirement commands. The single diagnostic used `freeze --plan plans/six-v4.json --review rejected`. Neither historical command that starts a game nor a live follow-up command is part of verification. Use the [version ledger](Phase-Ledger.md#six-way-follow-up-v4) for actual checkpoints and exceptions.

### Execution differences from the original schedule

These are historical command forms only. After `isolate`, the two registered exports waited for the compiler via `python3 -I -B run_six.py continue-export --plan plans/six-v4.json --live-game` before the first launch. After the first 429 and the operator's credential refresh, `python3 -I -B run_six.py independent --plan plans/six-v4.json --live-openai --refresh-zshrc` used one unattempted Astra draw. This also failed, so the initial neutral pass used `python3 -I -B run_six.py question --plan plans/six-v4.json --live-local`. The first masked ratings were sealed separately. After the start of local pair 1 the [checkpoint sequence](Six-Way-Protocol.md#operator-requested-pause-between-local-worlds) superseded the nominal pair order. Use the [observation, join and exhibit sequence](Six-Way-Protocol.md#masked-review-and-independent-reconciliation) to trace how the records were closed.

The finance journal places the first valid Terra and Astra responses at 18:24:16 and 18:24:20 CST on 22 December 2026. The first and last live generation receipts were 18:42:41–19:03:55 for Terra and 19:17:46–19:40:28 for Astra. These times exclude setup, the initial static checks and final retirement. Funding recovery and serialized build ownership determined the order. There was no scheduled 19:00 start.

## Boundaries and identifiers

* The [guide](Caves-of-Ooo-OpenAI-Six-Way-Experiment-v4.md) arrived on the simulator branch at `16a3729c3a38703bc1f5c428f36169c971b015cf`. The frozen registration at `0db23c7c4a2b996b44b2c3cbfc318f549106539a` has SHA-256 `6ac048152d844baf25ef5f5f2f3236ac9f8cd62ccaf7bdbddb4bc2c65845236a`. The game export was `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d`. The isolated launcher fingerprint was `d1cff77aea22143d0f30f3f0bd85a25660dc991d3c1614829d5b394b1e3e2ec0`.
* All fresh starts use 1280 × 800, a neutral profile without an assigned livelihood, combined layout, up to eight actual recent inputs, native timing and weather. The first request has one screen. Subsequent requests have the previous and current full frames in that order. Archived cases retain their original profile and dimensions. No cropping, OCR, investigator data, prior model replies, explanations, action correction or keys pressed on a player's behalf.
* The dedicated offline service used Ollama 0.40.25 and Qwen3-VL 8B Instruct Q4_K_M, layer `70e58e37beb15464e19aa903dedb2cba828b89c0fb186f75ff2738c7347b96eb`, temperature 0.6, context 8,192 and at most 64 generated tokens, with seeds matched within the local comparisons. The [plan](../plans/six-v4.json) preserves draw settings. The historical provider and game remain unchanged.
* Cloud requests used `gpt-6.1-terra` and `gpt-6.3-astra` on Standard, original detail, low reasoning and a 1,024-token total ceiling. No matched cloud seed. Internal model image processing is unknown. Explicit cache mode had no breakpoints. The provider received only the authorized player content and request fields. No tools or conversational state. Disabling storage does not establish zero provider retention. See [data controls](https://developers.openai.com/api/docs/guides/your-data).
* The [Standard prices](https://developers.openai.com/api/docs/pricing) were $1 input and $5 output per million tokens on Terra, $8 and $40 on Astra. [Explicit caching](https://developers.openai.com/api/docs/guides/prompt-caching) with no breakpoints and [free input counts](https://help.openai.com/en/articles/4936856-understanding-and-counting-tokens) were checked separately. The initial calibration covered both resolutions and templates. The four exact counts per model were 2,186, 2,285, 3,045 and 3,144 tokens. Live admission allowed 3,400 input tokens. Every cloud generation used its own exact count. The original conservative count reserves remained until separately reconciled.
* The two early HTTP 429s consumed one generation opportunity apiece. The first retained no subtype. The second reported a quota condition. After the operator changed funding, only unattempted registered draws were used. No request ID or possible keyboard delivery was repeated. The first local start preceded restored access. A requested pause preserved its unstarted partner until after both cloud pairs. The collection order and response times differ, which limits comparisons.

## Final usage and exposure

Confirmed generation cost was **$5.421881**. Two earlier HTTP 429s have no verified usage and retain **$0.073293** in full. The sum of these exposures is **$5.495174**. At this boundary the uncommitted allowance was $14.504826 with $0.000000 still assigned to future work. The maximum simultaneous commitment was $19.760425, including unused reserves, inside the $20.00 ceiling. A reservation is a risk bound. Confirmed cost comes from model, tier and usage receipts at the published rates. The account invoice was unavailable.

Across all providers there were 554 generations, 388 of them sent to OpenAI, and 388 separate counts. All completed counts reconciled to zero charge. 549 responses passed structure and action or question validation. Excluding questions and unresolved attempts, the 378 valid OpenAI decisions cost $5.324650 altogether, or $0.014086 each on average.

| Block | Generations | Valid | Counts | Input | Output | Of which reasoning | Confirmed USD | Open risk USD | USD / valid decision |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Qwen choice | 30 | 30 | 0 | 76000 | 423 | — | $0.000000 | $0.000000 | $0.000000 |
| Qwen question | 4 | 4 | 0 | 8977 | 50 | — | $0.000000 | $0.000000 | — |
| Qwen live | 132 | 129 | 0 | 321060 | 1926 | — | $0.000000 | $0.000000 | $0.000000 |
| Terra choice | 30 | 29 | 30 | 80214 | 933 | 376 | $0.084879 | $0.007293 | $0.002927 |
| Terra question | 4 | 4 | 4 | 10119 | 152 | 22 | $0.010879 | $0.000000 | — |
| Terra live | 160 | 160 | 160 | 493130 | 6437 | 3267 | $0.525315 | $0.000000 | $0.003283 |
| Astra choice | 30 | 29 | 30 | 79257 | 503 | 0 | $0.654176 | $0.066000 | $0.022558 |
| Astra question | 4 | 4 | 4 | 10119 | 135 | 0 | $0.086352 | $0.000000 | — |
| Astra live | 160 | 160 | 160 | 493055 | 2896 | 30 | $4.060280 | $0.000000 | $0.025377 |

The local token columns cover valid answers. The three additional rejected Qwen taps consumed 7,664 input and 39 output tokens. Their generation records ended normally. One supplied two ordinary keys in one tap and two supplied none. No rejected reply reached the player. Across all returned generations the largest outputs were 18 tokens on Qwen, 104 on Terra and 40 on Astra. No output-cap stop was recorded. Nine one-second pauses had a result without a keyboard press. No voluntary stops. Neutral answers have no decision price. OpenAI counts and usage agree for the same request. Output includes reasoning once. The single diagnostic had no model calls.

## Disk and cleanup

The study root, private temporary files, Unity exports and managed domains shared one volume. The first measured free space was 226915561472 bytes. The observed minimum was 216668459008 bytes (201.788 GiB). The observed study peak was 7261632032 bytes (6.763 GiB). The largest projection including the 2 GiB margin was 33.254 GiB within 40 GiB. The smallest available headroom after all reservations and the 25 GiB floor was 153.078 GiB. Publication retained 452606464 bytes (0.422 GiB) against a 6 GiB target. The first post-publication audit measured 222378156032 free bytes, a net change of -4537405440 since enrollment. Shared-volume activity and file cloning affect free space. No projected savings were credited.

The 2,475 ordered samples below cover every interval exactly once. Peak and minimum refer to samples during that interval. Polling cannot exclude a transient change between checks. The free-space delta spans adjacent boundaries. All six rightmost columns are measured bytes at the boundary. The meter uses the larger of a file's logical and allocated bytes. The last boundary is publication of the playback indexes. Read-only checks measure the volume again without adding samples. Play includes observations, keyboard records and screenshots. Model includes source cases, retained requests and replies. Domains are protected Mac saves and preferences. Other includes the study journals, retained service records and quarantine directory.

| Through | Samples | Peak GiB | Min free GiB | Free Δ GiB | Build records | Play | Model | Domains | Other | Total |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Isolation | 0–114 | 6.708 | 205.400 | -0.281 | 36755680 | 0 | 4209312 | 6590208 | 681728 | 48236928 |
| Diagnostic | 115–225 | 6.375 | 205.155 | -0.534 | 50060096 | 2341216 | 4209312 | 8115776 | 1141632 | 65868032 |
| Static funding | 226–236 | 0.061 | 210.515 | -0.001 | 50060096 | 2341216 | 4242336 | 8115776 | 1239936 | 65999360 |
| First choices | 237–271 | 0.062 | 210.513 | 0.941 | 50060096 | 2341216 | 4374432 | 8115776 | 1404032 | 66295552 |
| Other provider check | 272–275 | 0.062 | 211.419 | -0.037 | 50060096 | 2341216 | 4382688 | 8115776 | 1408128 | 66307904 |
| Local questions | 276–282 | 0.062 | 211.402 | -0.017 | 50060096 | 2341216 | 4399200 | 8115776 | 1457536 | 66373824 |
| Local 1, first | 283–546 | 6.437 | 205.549 | -0.433 | 63364512 | 45137984 | 4729440 | 11230432 | 2663168 | 127125536 |
| Local checkpoint | 547–548 | 0.118 | 210.969 | 0.001 | 63364512 | 45137984 | 4729440 | 11230432 | 2663168 | 127125536 |
| Further choices | 549–659 | 0.119 | 210.970 | 0.010 | 63364512 | 45137984 | 5175264 | 11230432 | 2798336 | 127706528 |
| Cloud questions | 660–677 | 0.119 | 210.977 | -0.003 | 63364512 | 45137984 | 5241312 | 11230432 | 2798336 | 127772576 |
| Terra, first | 678–1020 | 6.480 | 204.973 | -0.650 | 76668928 | 79674080 | 5901792 | 14263392 | 3495808 | 180004000 |
| Terra, second | 1021–1362 | 6.538 | 204.436 | -0.525 | 89977440 | 128083392 | 6562272 | 17275872 | 4062208 | 245961184 |
| Terra closed | 1363–1363 | 0.229 | 209.802 | -0.000 | 89977440 | 128083392 | 6562272 | 17275872 | 4066304 | 245965280 |
| Astra, first | 1364–1704 | 6.590 | 203.928 | -0.529 | 103281856 | 164225248 | 7222752 | 20411232 | 4763776 | 299904864 |
| Astra, second | 1705–2045 | 6.639 | 203.350 | -0.575 | 116578080 | 199506880 | 7883232 | 23845600 | 5395712 | 353209504 |
| Astra closed | 2046–2046 | 0.329 | 208.698 | -0.000 | 116578080 | 199506880 | 7883232 | 23845600 | 5395712 | 353209504 |
| Local 1, second | 2047–2207 | 6.700 | 202.815 | -0.555 | 129882496 | 253778496 | 8007072 | 25485856 | 6044288 | 423198208 |
| Local 1 closed | 2208–2208 | 0.394 | 208.142 | -0.000 | 129882496 | 253778496 | 8007072 | 25485856 | 6044288 | 423198208 |
| Local 2, first | 2209–2344 | 6.736 | 202.329 | -0.477 | 143186912 | 258706016 | 8077248 | 27044192 | 7671808 | 444686176 |
| Local 2, second | 2345–2455 | 6.763 | 201.788 | -0.534 | 156491328 | 261165824 | 8097888 | 28553376 | 8082816 | 462391232 |
| Local 2 closed | 2456–2456 | 0.431 | 207.131 | -0.000 | 156491328 | 261165824 | 8097888 | 28553376 | 8082816 | 462391232 |
| Playback indexes | 2457–2474 | 0.431 | 207.125 | -0.006 | 146296384 | 261014528 | 8097888 | 28553376 | 8644288 | 452606464 |

### Measured retirement

| Unit | Items removed | Logical bytes | Study reduction | Volume free Δ | Study retained |
|---|---:|---:|---:|---:|---:|
| Isolation | 10 | 6771297335 | 7154515968 | 6067019776 | 48236928 |
| Diagnostic | 8 | 6396857765 | 6775635840 | 5756473344 | 65868032 |
| Local 1, first | 8 | 6397441662 | 6784786304 | 5719642112 | 127125536 |
| Terra, first | 8 | 6396805035 | 6777798528 | 5746057216 | 180004000 |
| Terra, second | 8 | 6396134780 | 6774275968 | 5743255552 | 245961184 |
| Astra, first | 8 | 6396374615 | 6775754720 | 5735907328 | 299904864 |
| Astra, second | 8 | 6396225810 | 6775017344 | 5741477888 | 353209504 |
| Local 1, second | 8 | 6396500595 | 6770560896 | 5720109056 | 423198208 |
| Local 2, first | 8 | 6397041448 | 6778466176 | 5729026048 | 444686176 |
| Local 2, second | 8 | 6397069823 | 6787387264 | 5737144320 | 462391232 |

All values except the item count in this table are bytes. These deltas cover cleanup alone. The 82 removed entries were allowlisted files or trees totalling 64341748868 logical bytes. Their measured study reduction was 68154199008 bytes. Across those intervals the shared volume gained 57,696,112,640 free bytes in total. Other uses of the same disk prevent attributing a precise physical space saving to this study. Each export retired the study's temporary source copy, clone, tar, scratch, two temporary input helpers, application and intermediate compiler output. Isolation used a second application and intermediate output. The two apps remained intact for all five launches, including three cold resumes. All ten registered units retired. No eligible item was skipped. No repository, shared cache, managed domain, prior study or primary recording was a candidate. No study import cache was kept. No duplicate video or image export was needed.

Each unit passed full binary, source and script inspection before quarantine, offline replay while staged and verification after deletion. The retained descriptors, hashes, driver records, logs, snapshots and exact deletion lists support repeatable verification of those inspections. Their state is *verified before removal*. The original disposable binaries cannot be inspected again.

Study usage fell by 10,678,240 bytes between the first two review-note checks, outside cleanup. No additional deletion is logged there. File allocation can change independently of content. The cause is unconfirmed. After publication all required recordings and receipts still passed verification. Both earlier archives matched the original [whole-store inventories](Phase-Ledger.md#v41--accounting-fixtures-passed), covering 1,207,428 files. The original ten-hour archive stayed outside the study and inventory scope.

**Final verification sample, 03:02 UTC on 23 December.** The read-only meter reported **451,566,080 bytes (0.421 GiB)** retained. The only change in the category breakdown since publication was Other, now 7,603,904 bytes, down 1,040,384. All recorded phase boundaries and retirements matched exactly. The journals, checkpoint, playback pages, sources and receipts verified. No additional deletion was recorded and no credit is assigned for this change. The shared volume had 222,328,066,048 bytes available, down 4,587,495,424 since enrollment.

## What the API records establish

The two complete Terra starts cost $0.525315 and the two Astra starts cost $4.060280. That is about 7.73 times as much for the same number of live decisions. For all static and live requests combined Terra accounted for $0.621073 and Astra $4.800808. Unresolved upper bounds are $0.007293 and $0.066000 respectively. Measured tokens and prices explain the difference without relying on simulated cost forecasts.

The peak simultaneous commitment of $19.760425 occurred under the original funding plan. After the 160 Terra decisions, 160 additional count holds reconciled to zero. The previously untouched Astra pair could therefore be increased from 70 to 80, with $16.345600 reserved for the two full caps. Only $4.060280 of that became spending. No cloud block or chargeable operation remains open apart from the two original attempts with missing usage. No approval to spend the unused remainder on another study is implied.

## Revision index

The ledger gives the experimental boundaries. These are the corresponding simulator commits in order through the final analysis code. The separately supplied document at `37509d1cf` is outside this study and remains on hold. To examine the branch history locally, run the following from the repository root.

```sh
git log --reverse --format='%H %s' 16a3729c3a38703bc1f5c428f36169c971b015cf..b12ca869ceecc8b6cbec2a13a741c0595bcc837a -- Tools/PlayerSimulator
```

<details>
<summary>Study implementation, collection, review and reporting commits</summary>

| Commit | Change |
|---|---|
| `55c754c19fe58a497d380f8ab7adb8c6b8de015f` | Pin the six-way protocol and reproduce both closed campaign checks |
| `bd03bf94adbb8d6612439911650f0140b1d92f94` | Serialize the study against both archives and journal exact block and request liabilities |
| `9b23d5612494dfdfcd7312f3a13da0a33077bf6b` | Stage only registered study artifacts and guard measured free space and replay through retirement |
| `a42195ae394a0ba57852aa14a6c12a85d22573a8` | Freeze the six-arm schedule and validate isolated Responses and local provider replay |
| `8f3dc105646ab8e8807b409d89843e05de2a5e39` | Verify historical pre-choice evidence and challenge scoring against six simple controls |
| `e89130f12bba21879836f322072ff89e5559eb13` | Gate the dedicated Unity launcher on joint ownership, finite capacity and verified build retirement |
| `26553650e4c2642a50c4d44e30f6fed5c47f8d71` | Qualify first-prompt and motion controls from one isolated capture without changing live views |
| `6f7a21ff4d27dbaafe6d6c06d274d2034ff7a57b` | Wait for compiler exit and verify unused isolation exports before first launch |
| `935ee9f8afd580ae5598f32430b0a6fb9c585237` | Freeze draw identities, calibrate from real input shapes and fund balanced study blocks |
| `edf5b62f112889bb0a426e53f4042f717a3fa1b3` | Tie paired autonomous choices to settled Unity deliveries and preserve blind replay |
| `2b15534441ebb8795c0da2886ab8f788e54dbaf4` | Require masked visible notes before joining outcomes and verify charges independently |
| `f769f99fe27771bea5382ca846878ab0f8d5a544` | Mask neutral answers for separate control, bearing and change judgments |
| `0db23c7c4a2b996b44b2c3cbfc318f549106539a` | Record the failed motion contrast and retain only eligible historical cases |
| `ad62ed06870babb7fdd62500958bf0177a18a1a7` | Preserve initial seal and hold through distinct unstarted provider eligibility checks |
| `051f586b2ebdcf4a98350cf0e0260c50e9044271` | Refresh a single literal Mac environment setting only on explicit study access |
| `f6ca94b368cf62388780d74ed91d104059585c61` | Reconcile only confirmed free count operations without releasing unresolved exposure |
| `8ef29b50c11a9e1be85a8381f1fbc676ecc4fcdb` | Record the refreshed credential quota denial and preserve both failed draws |
| `45a212acdb6a5c6f95a1f14e940a89ed2582a90c` | Publish per-context choices, negative controls and a distinct timber cue observation |
| `eeca3817914bdc2e589d0476c866d91af88dbce5` | Admit only unused registered draws after operator-confirmed funding and replay prior seals |
| `e4ad98baa26459fe84da171eb311347d6aa0c383` | Separate the unlabelled playback index from measured review of closed lives |
| `28dac7f7fa922a518cffa29d9034bc6572358dfc` | Recompute complete-context contrasts and separate decisions, deliveries and live windows |
| `8ef2d418a07f3f5c103653309d374b63e12c5ce2` | Checkpoint the unlaunched local assignment and give both cloud pairs priority |
| `e9823b88e6c52add9bbbced9229f2d3f685945ac` | Record verified local checkpoint and restored Terra and Astra access |
| `b88aba094ca0097c3105f8d262ee32f5df2e576a` | Compare all six static arms with separate question ratings, missing contexts and fixed policies |
| `82554495895baa27fb3048194bb1f33b1d8db701` | Report measured capacity changes at each study boundary and verify per-volume totals |
| `d6ddaadd6ef612c2e133031a40460a4aa4dacff7` | Reconcile Terra usage, retirement and capacity before the full Astra pair |
| `b09f59b28f3aed8a9522a336b63b9f0d507f94f2` | Close all paid measurements and verify the deferred local slot before use |
| `9526b1679dc17122f24c485f1aa22b758f5462d3` | Distinguish terminal decisions from delivered steps and link private playback to recent inputs |
| `20667abe30bdd3217c70bb86f2881d751cb5f785` | Close all eight starts and verify replay, spending, storage and preserved archives |
| `f84196b5059d6295593696385d90571b12ebf7de` | Index delivered direction prompts and timing evidence for read-only review |
| `e17d5b8fd3b6bab6dd4a6a68e8214dce8c137ac6` | Compare six player configurations with recorded choices, latency and uncertain pursuit |
| `b12ca869ceecc8b6cbec2a13a741c0595bcc837a` | Reproduce pooled inference and key timing from the eight sealed lives |

</details>
