# Astra subscription · evidence and independent review

**Closed on 23 December 2026.** The approval covered the [subscription study](Caves-of-Ooo-Astra-Subscription-Parity.md), including the documented [amendments](Astra-Subscription-Protocol.md#d2--owner-approved-reader-checks-and-revised-allowance-ceiling). The two fresh lives and the fixed choices are complete. Use read-only review. Never reset, replay inputs, repeat an attempt or overwrite a judgment.

## Read the recordings

On the recording Mac the private root is `~/coo-verification/player-astra-plan-v1/`. The repository contains the simulator and aggregate results. Keep the recordings, logs, sign-in state and raw answers local.

1. Open `records/visible.html` in that directory. Observe both unlabelled sequences. Record a first opportunity, any uncertainty, the chosen control, a consequence, two possible follow-ups and any later reversal. Try to find an alternative explanation. Keep these notes separate. This pass is possible without consulting the results or running a program.
2. After recording your judgments, open `records/index.html`. **Model views** shows the previous and current images and at most eight delivered inputs. **Before key-down** compares the choice with the last sample. **Result** shows what followed. Use the arrows, the step slider or a URL fragment such as `#E1-14`. Space switches between the decision and outcome. The receipt links are local. One-based choice n uses capture n and key and result batch n + 1.
3. Inspect the original pair under `~/coo-verification/player-six-v4/records/` separately. Codes are local to their study. Compare the same types of opportunities. A shared step number in two different worlds has no special matching status.
4. Run the checks below. Read the [decision](Astra-Subscription-Findings.md) and [live assessment](Astra-Subscription-Live.md) last. Challenge any inference of intention based on key diversity alone. The same observer built the study and reviewed the initial evidence.

### Reproduce without inference

Use Python 3.12 from [the installed environment](../README.md#install-and-verify-offline). The recorded verification used Python 3.12.12 with the optional macOS environment. No token, API key, account lookup, server, Unity process or network access is required. Use the original checkout and stores for the recording commands. The root and the study registration are checked. A missing store is a failed prerequisite.

```sh
cd Tools/PlayerSimulator
. .local/astra-auth/bin/activate
sh Review/offline.sh
node Review/replay-ui.cjs
```

The Node check is optional and uses synthetic events. For a different machine with the base environment use `. .venv/bin/activate`. The optional signed-token test can skip there. Only the recording Mac can check the private records. Run these one at a time after the visible pass.

```sh
sh Review/offline.sh --recordings
python3 -I -B run_six.py verify
python3 -I -B run_subscription.py parity
python3 -I -B run_subscription.py status
python3 -I -B run_subscription.py reference
python3 -I -B run_subscription.py verify
python3 -I -B run_subscription.py compare
python3 -I -B run_subscription.py report
```

The subscription commands above disable writes, sockets and child processes, acquire the appropriate study locks, and print to the terminal. Keep that output private. `collection_closed` is true and outstanding attempts are zero. `stopped` is false because neither the stop button nor the fallback stop was used. No new work is assigned.

* `parity` replays the [160 historical inputs and wire receipts](Phase-Ledger.md#s11--exact-construction-passed), eight construction cases, six reversed-image checks and 34 fixed registrations locally. Both ordered proofs must match. No archived life is resubmitted.
* `verify` checks the journal and budget, the [closed transport condition](Astra-Subscription-Protocol.md), model echoes, all assigned static stages, grades, builds, cleanup, closures and the observation-to-measurement join. It reconstructs both HTML pages. A passed audit can include unsuccessful pilots.
* `compare` reports action agreement and grades using registered exclusions. `report` recomputes all four lives over their common horizon, with a separate recount from the source choices and physical event receipts. See [interpretation of the review fields](Astra-Subscription-Protocol.md#reading-the-closed-comparison).
* The two sealed HTML pages total 127,622 bytes and reference existing files. A local smoke check exercised all 160 step links, both image comparison modes, recent histories, all 960 result, pre-key, decision and receipt references including repeats, and refusal of step 81. This check used the repository template in a simulated document. It did not start a browser or confirm rendering in every browser.

| Evidence | SHA-256 |
|---|---|
| r01 observation | `a3fd2782ab0874e8465be346092e19dcdb80ee43d652f1bc03faaff8b72b0cf4` |
| r02 observation | `c93ed2a5cde30cf44fd8bc1955726563405357c923c9d452feb32a992ff9ce6f` |
| r01 measured record | `d26b9c6ab7ac1b937ee51d54ea8010d9600b2384f15ba5c3339590bf355b5f20` |
| r02 measured record | `f2060f78bed7f2f44f150313af6293982abe22517375d8bcf7625dedcedb5fb5` |
| Visible page | `44ff091e1f5dcfeb360afda80380cfd3459a597ccf4263d01dd19922c54f1250` |
| Measured page | `cfdf44262fc93a7d08bd05e900bb4e7563daccc4e3d8789aa3d22caa456d819d` |

## Funding and time

The experiment used the simulator’s own Sign in with ChatGPT session. The owner confirmed additional credits were off and attested to a weekly app cap of 10% or less. These are external controls. There was no independent app-level meter or settings readback in the responses. See [OpenAI app limits](https://help.openai.com/en/articles/20001542-using-your-chatgpt-plan-in-other-apps-and-sites) and the [plan inference guide](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference). No credit setting was changed by the simulator.

The owner raised the original 195-attempt ceiling to 500 and delegated allocation. [D2](../plans/astra-subscription-d2.json) restored the full 80 + 80 historical window and capped this assignment at 199, including every unsuccessful pilot. All 199 are spent, with 199 receipts. The 301 attempts of arithmetic headroom carry **no further assignments**. The first intent at 06:49:03 UTC and final receipt at 08:12:23 UTC span 1 h 23 min 20 s including interruptions, diagnostics, fixed work and builds. The two live processes occupied 621.253 seconds in total.

| Group | Attempts | Measured totals | Known tokens |
|---|---:|---:|---:|
| Synthetic pilots | 5 | 1 | 3,046 |
| Original fixed choices | 15 | 15 | 40,711 |
| Revised fixed choices | 15 | 15 | 42,207 |
| Neutral questions | 4 | 4 | 10,251 |
| Original life | 80 | 80 | 243,802 |
| Revised life | 80 | 80 | 252,515 |
| **Total** | **199** | **195** | **592,532** |

Known usage is 588,748 input and 3,784 output tokens. The 199 reasoning tokens are already in output. The four failed pilots have unknown usage and could have reached the service. The two live runs accounted for 496,317 known tokens. All 195 successful results reported zero cached inputs and zero cache writes. The effective cache mode was unreported.

**Additional API spending was $0.** There was no API-key generation, token-count request, fallback or new credit purchase. This is a transport and journal check. No provider invoice was available. The [historical API pair](Six-Way-Findings.md#recommendation-for-review) cost $4.060280 by API usage accounting. That belongs to the earlier study. Tokens, historical dollars, a request cap and a shared plan meter do not give an app-specific allowance fraction. The fraction and sustainable weekly gameplay duration remain unknown.

## Storage and isolation

The controller used the protected simulator locks, separate app identities and a fresh state for each life. Five alternating isolation launches including three cold restarts verified independent saved state over 25 batches. Both real lives used the pinned game, muted background operation and the private Unity keyboard. The driver exposed no global input. Existing builds, campaigns and the ten-hour archive were outside the cleanup manifests.

A total of **703 recorded capacity samples** yielded a study peak of 7,244,485,352 bytes (6.747 GiB) and minimum available space of 214,442,528,768 bytes (199.715 GiB). The largest forecast including reserved space was 35,753,477,512 bytes (33.298 GiB), below 40 GiB. Minimum remaining headroom after the free-space floor, additional work and margin was 159,213,695,168 bytes. Polling cannot prove the absence of a shorter unsampled peak.

| Retired unit | Entries | Logical manifest bytes | Decrease in sampled study bytes | Retained immediately after |
|---|---:|---:|---:|---:|
| Isolation | 10 | 6,771,535,576 | 7,157,444,608 | 87,040,744 |
| Original life | 8 | 6,397,225,365 | 6,787,101,344 | 138,843,560 |
| Revised life | 8 | 6,396,310,652 | 6,778,606,240 | 190,290,024 |
| **Total** | **26** | **19,565,071,593** | **20,723,152,192** | — |

Logical lengths and the sampled footprint use different accounting, including allocated blocks. Sequential decreases can exceed the peak. Neither total measures a guaranteed increase in free space across the shared device. Each retirement required writer and ownership checks, the intact verification, staging and the post-removal audit. Quarantine contains zero entries. Retired binaries no longer exist for independent inspection.

The final sample after observations and pages was **190,568,744 bytes (181.741 MiB)**, below the 6 GiB retention target. It includes the optional environment, build proofs, protected state, journals, measurements and local gameplay evidence. Pages reference retained frames. No additional video or exported screenshot set was created.

## Revisions

Game `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d` · closed simulator reference `e7e666576b1c6352f5cc776b4f90214c0138d09c` · design `d1b6baa344203f47a8e7cbb59b61b7e267839e46`. The following list ends at the software used for the final checks. A collection row identifies the checkout under which the corresponding private evidence was obtained. The evidence itself stays off Git.

<details>
<summary>All 22 checkpoints through the analysis code</summary>

| Commit | Work at that revision |
|---|---|
| `e0124a1fc042921072fa093c5c7a6975daf907a7` | Register the protocol and gates |
| `933be2db9b57178e6c0a03224860d356ab8cc98c` | Verify archived inputs, generation bodies and fixed opportunities |
| `6009a9373a49edc285fbc50fdf1e583e6a29babb` | Implement native Keychain sign-in and bounded streaming |
| `4723b73597bb0cc91c647cebd499bf38479623c4` | Expose independent stop and usage controls |
| `e4b431ddcf77b9f6eb6a06db86c5c56f114869b3` | Verify the account-specific model listing |
| `8a8fca4c4c40eb48815ce5810202f96505d64f9d` | Gate dispatch and delivery. Run original pilot |
| `6c6d41f7ce4c4c43d64b8b652d1e482ac18b1878` | Record rejected cache setting |
| `52b17fb625822d1ee5f4bd999f2cad29010efffa` | Register and execute the A1 condition |
| `fa227a7103907af98985cd458a690b7062d11f59` | Preserve unresolved failure and improve diagnostics |
| `7b4fcf9bf19f8d3a89b88ef73f47911cae994dbf` | Rehearse the entire pipeline on synthetic data |
| `19ebd4f3cf69a24b80b532f0c1ba475e5efa071c` | Measure the historical API windows |
| `b57bc47877eaf51a28602d904df5da92760683e3` | Bind and run D1 |
| `cda4d5ff10790a43a91cac0523df4b30fdfbcd98` | Validate event framing independently of content type |
| `3511bf19c4946dc60b77e0a6cec7c850985b17d6` | Check stream agreement and usage fields |
| `f9b3ef1527027c88350d9d947787346156ba58a6` | Restore the 80-decision allocation and run D2 check 1 |
| `bdaa2e2a09a8a09b172b8ff873a1282a945fc9fd` | Recognize metadata separately. Run D2 check 2 and fixed draws |
| `0d1c34461d6633fde069536c912a7a7454afe75d` | Record pilot success and fixed seals. Grade masked answers |
| `459fe8db2bad1740950c49672bb219400691de1e` | Confirm matched choices and run isolation |
| `1444c03ff35f7b8a5481528a3346ae5ee5a9bc8d` | Record isolation proof. Collect E and F |
| `48bdfeaa19c50ae787847742517792c2a21860a0` | Close both lives. Seal observations and publish private review |
| `e3d91a2330fc46628adc3265df9290cdb89de40b` | Independently recount both pairs |
| `47532be9ebecdb770de17069481d517517b5f29a` | Index repeated views and footer changes. Final analysis code |

</details>

The [phase ledger](Phase-Ledger.md#astra-subscription-study) includes the gates, preserved failures, amendments and final review status. No Campaign 2, new local comparison or extra life is authorized.
