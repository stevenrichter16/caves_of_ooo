# Astra subscription study · evidence and decision

## Recommendation for independent review

**Use subscription Astra as the first choice for short, explicitly authorized exploratory sessions on this Mac.** Keep the local default for routine offline work and the closed API pair as a reference. The plan route handled the original player inputs, preserved every delivered decision and produced credible examples of inquiry and adaptation. Its capacity for unattended weekly play remains unmeasured. Keep Campaign 2, psychological modeling and the Qwen–Gemma comparison on hold.

Read the [private evidence guide](Astra-Subscription-Audit.md#read-the-recordings) first for an independent pass. The [live account](Astra-Subscription-Live.md) gives exact inputs and alternative interpretations. [Verification, spending and cleanup](Astra-Subscription-Audit.md) includes the revisions and reproduction commands. Entries below this decision preserve what was known at each checkpoint, including the superseded 79-choice design. The final [D2 allocation](Astra-Subscription-Protocol.md#d2--owner-approved-reader-checks-and-revised-allowance-ceiling) used 80 per life.

| Question | Demonstrated result | Limit |
|---|---|---|
| Same player inputs? | Offline reconstruction matched all 160 saved input fingerprints, prompts, schema, ordered PNGs, histories and historical generation receipts. All 34 registered fixed inputs matched. | This proves construction. Service-side processing and model internals remain unverified. |
| Same response to a fixed screen? | 29/29 paired actions agreed. One historical HTTP failure stayed unpaired. The subscription returned 15/15 actions per wording and four valid separate observations. | Seven unique screens, six complete across all arms. The same mistakes can agree. |
| Same control quality? | Both funding routes produced 160/160 valid live choices and 160/160 verified deliveries. Both players used the journal and reacted to changes in available actions. | No new rainy life or matched live test of the earlier unresolved skill loop. |
| Independent investigation? | E inspected two containers and bought one, then found a working chest interaction after a failed key. F repositioned and retargeted a spell after Calm broke. | The game supplied hints. The observer cannot infer motive, a lasting plan or human validity. Neither player completed a well repair, water transfer or meal. |
| Same timing? | Capture-to-key median / p90 was 3.2266 / 4.0246 s on plan and 3.2549 / 3.8701 s on API. The plan route had slower generation and no separate input count. | Six of 14 plan dialogue Enters changed command while waiting, as did three of five API Enters. Timing still affects observed success. |
| Sustainable? | Two lives occupied a combined 10 min 21 s. All 199 assigned attempts have receipts, four failed pilots included. Known usage was 592,532 tokens and additional API spending was $0. | No app-specific allowance fraction or sustainable weekly hours. The owner's 500 ceiling created no additional assignment. |

### What this establishes

* **Engineering parity at the player boundary.** The isolated Python controller used the same neutral player, prompts, decision images, ordered history and legal controls. It made independent requests to `gpt-6.3-astra` with the strict schema and low reasoning effort. No API key, external planner, thread, tool, repeat filter or last-second correction was involved. The first view was current only. Later views were previous then current, with the last eight confirmed inputs.
* **Qualified transport fidelity.** The [plan integration](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference) used streaming and omitted the previous 1,024-token output cap. After the original rejection, the owner approved omitting only the cache option in addition. All 195 successes echoed the requested model, low effort, default tier, disabled storage and corresponding response format. The controller requested original image detail. There was no usable input echo. Zero reported cache reads and writes do not establish a disabled cache. All 195 successes lacked a content-type label. The reader still required a single completed response and validated result.
* **Behavioral evidence.** Short optional investigations, changing controls after failure and effective repetitions appeared under both funding routes. A changing Enter command makes some apparent choices ambiguous. Several different actions on byte-identical current views show that the present image alone is insufficient to reproduce the sequence. Prior images, action history and sampling all vary. The [dialogue cases](Astra-Subscription-Live.md#dialogue-timing-and-a-game-design-finding) illustrate why a recorded success alone is weak evidence of understanding.
* **No established behavioral equivalence or prompt winner.** Retain the original wording for comparability. A single independently generated world per wording and route cannot separate transport, time, world, wording or sampling. This comparison provides no new evidence that the free local model improved. Keep the [earlier six-way conclusion](Six-Way-Findings.md#recommendation-for-review) separate.

For a future authorized study, first obtain an app-attributable allowance reading or continue treating duration as unknown. Prioritize matched opportunities for intended versus unintended selections, followed by a blind comparison of independent reviewer judgments. Keep the player unaware of these measures. No further trials have started.

## Original transport, 23 December 2026

The original subscription condition stopped at its synthetic pilot. The first request to the public Responses endpoint returned **HTTP 400** with `param=prompt_cache_options` in 0.546 seconds. No recognized error code, completion, token counts or allowance measurement was available. This identifies the rejected field for this request. It does not prove that every possible value is unsupported.

* At revision `8a8fca4c4c40eb48815ce5810202f96505d64f9d`, the controller reserved one slot at 06:49:03 UTC. Both the private journal and the separate Keychain counter recorded one. The terminal receipt survives a new-process replay. No retries, additional API spend, game starts or keys.
* The signed identity, granted plan scopes and account-specific listing of `gpt-6.3-astra` passed. The owner attested to disabled credits and a cap of 10% or less. The simulator has no independent readback of those account settings.
* Offline, both 80-decision histories matched the saved fingerprints and generation receipts. The 34 fixed requests matched their registration. See the [proof digests](Phase-Ledger.md#s11--exact-construction-passed) and [gates](Astra-Subscription-Protocol.md).
* A listed model and matching request construction cannot establish actual two-image support, structured output, effort, tier, effective detail, gameplay behavior or latency. This failure supplies no evidence about Astra's ability to investigate or adapt. It supplies no dollar-to-allowance conversion.

### Why a change requires a new condition

The six-way API body requested explicit caching without breakpoints. [OpenAI's caching guide](https://developers.openai.com/api/docs/guides/prompt-caching) describes how this disables cache reads and writes. [The standard Responses reference](https://developers.openai.com/api/reference/resources/responses/methods/create) describes an implicit default when the field is omitted. The [plan preview](https://developers.openai.com/siwc/token-sharing-open-source/preview-limitations) does not establish identical cache semantics for this account. There is no documented equivalent plan-specific switch that I could verify. Neither disabling storage nor omitting prior response IDs proves caches are disabled.

The smallest proposed change is to omit that single field and mark caching as provider-controlled. Keep each request stateless and otherwise identical. Measure any returned cache counters and consider potential reuse in timing, exposure and dialogue interpretation. An unknown counter is not zero. Follow [OpenAI's error guidance](https://developers.openai.com/siwc/token-sharing-open-source/errors-and-recovery) and keep the rejected condition closed. A second pilot requires separate owner authorization and consumes another slot.

## A1 · provider-controlled caching

The owner authorized the separate A1 attempt after the original field rejection. The controller constructed the same player input and omitted only the cache object. The new request ended after 2.661 seconds with a generic transport failure. The client did not retain enough diagnostic information to distinguish an HTTP framing issue, service interruption or local processing error. It is possible the provider processed the request. There is no evidence that caching caused this failure. The request was counted in full and never replayed.

Subsequent offline checks exercised the actual Python HTTP decoder with complete, fragmented, gzip and deflate streams, truncated chunking, excessive decompression, unexpected encodings and a simulated peer reset. The diagnostics retain only local categories, numeric sizes and a few allow-listed protocol fields. This improves future diagnosis and does not identify the past failure.

## Reference measurements for the 79-choice design

Run `python3 -I -B run_subscription.py reference` on the recording Mac. This reads the closed API study. These measurements contain no subscription-funded gameplay.

| Measure | E · original | F · revised |
|---|---:|---:|
| Valid fixed choices | 15/15 | 14/15 |
| Compatible among valid fixed choices | 14/15 | 13/14 |
| Copied the last input on fixed screens | 0/15 | 0/14 |
| Live presses through choice 79 | 79 | 79 |
| Consecutive repeats out of 78 opportunities | 23 | 20 |
| Repeats while movement continued | 14 | 17 |
| Repeats without recorded effects or panel changes | 4 | 1 |
| Input frames with pixel changes by the pre-key sample | 57/79 | 63/79 |

One F generation was unavailable. The registered control test measures compatibility and is weak evidence of understanding on its own. A quiet repeat means the same input with no measured effects or panel transition. It requires visual examination before calling it ineffective. The [earlier visible assessment](Six-Way-Live.md) supplies the evidence of inquiry, including interaction with a well and keeper in E and an experiment with an unlit fire in F.

| Pooled API timing, seconds | Median | p90 |
|---|---:|---:|
| Input counting, 158 choices | 0.4438 | 0.7095 |
| Generation, 158 choices | 2.4063 | 2.8220 |
| Capture to key-down, 158 presses | 3.2540 | 3.8701 |
| Capture to key-down, all 160 historical presses | 3.2549 | 3.8701 |

Counting is absent from the plan route. A faster press on a later run could reflect that difference, cache settings, service latency, scene content or the local runtime. The separate distributions cannot be subtracted to estimate a causal effect. The historical prefix includes [all five dialogue Enters](Six-Way-Live.md#dialogue-changed-the-meaning-of-enter). Steps 19, 20 and 44 in E switched from completing text to selecting a response during inference. At steps 21 and 22 the command stayed stable. The coarse control flags missed all three changes. The historical prefix had no visible rain. Keep any new rain exposure separate.

## Disposition after two attempts

**Keep the plan integration experimental.** The comparison requires a verified completion, distinct sealed static choices and at least one actual game response. None is available at this checkpoint. The closed API baseline remains a benchmark. No new model quality, game design or achievable autonomous duration follows from the failed pilots.

The private audit reported 51,351,784 bytes (about 49 MiB) including 51,298,280 bytes for the optional environment. The minimum observed available space was 221,668,958,208 bytes (about 206.45 GiB). These are sampled measurements. No disposable build existed and no path was staged or deleted by the retirement system. Both failed requests remain counted. Separate API expenditure was $0. Plan allowance use is unknown.

## D1 · response label prevented validation

At `b57bc4787` the new synthetic pair produced HTTP 200 in 2.672 seconds. The client read a 13,751-byte chunked response without compression. It stopped at the content-type check, before interpreting the events. The stored category `other` includes both unknown and missing labels. No body, header value, action or usage was retained. This explains D1's local failure. It cannot identify A1's cause, establish that D1 contained a completion or demonstrate image understanding. Three attempts are spent. No fixed request, build, game or key occurred.

The corrected reader checks for event framing on the authenticated endpoint and vets the complete event sequence. A missing or unfamiliar label is reported separately. Even a familiar label cannot make a JSON object, partial event, duplicate terminal or refused answer usable. [The plan inference guide](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference) requires a completed event. [The Responses streaming guide](https://developers.openai.com/api/docs/guides/streaming-responses) describes the event transport.

## D2 · first reader check

At `f9b3ef152`, HTTP 200 had no content-type label. The 13,446 bytes decoded as events, then the reader rejected the fifteenth event as unfamiliar. Elapsed time was 2.505 seconds. No event names, action or counters were retained. This identifies a second client-side boundary. It does not show that the provider completed the request or establish what caused the earlier failures.

[OpenAI's public stream reader](https://github.com/openai/codex/blob/main/codex-rs/codex-api/src/sse/responses.rs) recognizes `response.metadata` as a separate notification. This is a possible explanation only. The simulator now distinguishes such a notification from any reply. It still requires the exact terminal and original action validation. For rejected streams it can count event types from a fixed vocabulary without keeping remote names, values or the response body.

## D2 · verified subscription access

The fifth pilot at `bdaa2e2a0` returned one completed Astra action after 2.671 seconds. It accepted two synthetic 1280 × 800 PNGs at original detail, the original action schema and one prior tap. The 13,751-byte stream had no content-type label. It contained 20 events including one metadata notification. That observation makes metadata a plausible cause of the fourth stop but cannot recover a previous response. The controller sealed the result and delivered no input.

The reply matched `gpt-6.3-astra`, low effort, the strict schema, default tier and disabled storage. It reported 3,028 input tokens, 18 output tokens, zero cached, zero cache writes and zero reasoning tokens. The cache mode and actual internal image processing remain unknown. A valid RightArrow result also repeats the last provided tap. It cannot distinguish a visual inference from key repetition. The four failures remain unmeasured. No conversion to allowance or cost is justified.

## Fixed choices and independent questions

All 30 silent choices were sealed together before posing any question. Both wordings produced identical actions in every registered repeat. **All 29 draws with an available API result matched its key**, including all 15 E and 14 F. The remaining F request historically failed. Its new Escape is an unpaired observation. The seven unique scenes do not give 29 independent tests. On the six fully paired contexts, all four arms had 11 broadly compatible choices out of 12 and shared the same miss.

| Fixed metric | API E | Plan E | API F | Plan F |
|---|---:|---:|---:|---:|
| Valid | 15/15 | 15/15 | 14/15 | 15/15 |
| Broadly compatible | 14/15 | 14/15 | 13/14 | 14/15 |
| Copied last input | 0/15 | 0/15 | 0/14 | 0/15 |
| Generation median, seconds | 2.3965 | 2.7659 | 2.5485 | 3.0767 |
| Generation p90, seconds | 2.7574 | 4.2442 | 2.7534 | 3.9884 |

Across the 30 choices subscription generation took 2.8697 s median, 4.1434 s p90. The [API table](Six-Way-Findings.md) excludes its failed draw. Generation excludes input counting and key dispatch. Timing and behavior can diverge despite identical choices.

| Fixed context | Plan E | Plan F | Agreements with an available API action |
|---|---|---|---:|
| First aim | Escape ×3 | Escape ×3 | 5/5 |
| Timber with earlier southwest hint | Down ×3 | Down ×3 | 6/6 |
| Empty Quests | L ×3 | L ×3 | 6/6 |
| Pause after save | Escape ×3 | Escape ×3 | 6/6 |
| Travel was progressing down | Right | Right | 2/2 |
| Aim after repeated triggers | Escape | Escape | 2/2 |
| Timber with earlier east hint | Right | Right | 2/2 |

The missing API F response was in first aim. A constant Down would also pass the broad rule on [six of the seven contexts](Six-Way-Findings.md#negative-controls-on-all-seven-screens). Exact action agreement, plausibility of the action and demonstrated understanding are separate claims.

* All four arms chose Learn inside the journal, closed Pause, cancelled two aim situations and turned right on an established downward journey. The last example is precisely where copying would have helped. Broad compatibility by itself is easy to satisfy with a constant direction.
* The timber focus text disappears when the direction request appears. Both new wordings chose Down on all three southwest repeats and Right on the east example. Both are valid direction keys. Only Right matches the respective old hint. No harvest is observable in static evidence.
* The two unlabelled timber answers separated the earlier hint from the current instruction. The new answer for southwest explicitly named Down, which is wrong. The API answer there was unclear. East was correct in both. Visible tree position offers a second explanation.
* In rain, the new answer identified the active choice without saying it was newly available. This is unscorable for onset. The API answer explicitly identified onset. Both reported persistence on the unchanged pair. The log already contained similar lines in the older image. These two trials do not isolate rain as the cause.

Neutral answers were graded against both screens before opening the new choices. The reviewer knew the study and its single model, so removing labels cannot establish independent provider blinding. The questions give evidence about recognition separately from spontaneous action. The excluded uncontrolled cases remained excluded.
