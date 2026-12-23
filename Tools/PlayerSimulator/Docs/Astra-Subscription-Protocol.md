# Astra on a ChatGPT plan · protocol 1

The owner explicitly released the [design hold](Caves-of-Ooo-Astra-Subscription-Parity.md) for the [bounded study](../plans/astra-subscription-v1.json) on 23 December 2026. The six-way study remains closed. This work adds an opt-in local controller and a new evidence root. The default stays local. No account rotation, API key, paid fallback, count request, additional credits, other model or extra life.

## Questions and gates

1. Can we reconstruct E and F exactly? Use the v4 builder with byte-preserved PNGs and the last eight confirmed actions. Compare an independent encoder with the complete historical generation body. Only streaming and removal of the output cap may differ. Require the eight published fixtures, six swaps, negative transport and delivery tests, and 160/160 matches to both saved inputs and wire receipts before inference. Historical reconstruction stays offline.
2. Does this account actually support that request? Register once under the simulator's own name. Use a browser, loopback callback, PKCE, verified OpenID identity, scoped permission, macOS Keychain and account-specific model discovery. Require app credits disabled and a 10% weekly app limit where available. Run one synthetic two-image choice with the real schema, no game or keyboard. Distinguish outgoing settings, accepted settings and actual echoes. Missing usage stays unknown. A rejection stops the study for review.
3. Does recognition transfer to action selection? Follow the eligible X draws in [original block order](Six-Way-Protocol.md), including the previously unfulfilled opportunity. Exclude the three uncontrolled contrasts s08–10. Seal 15 E and 15 F silent responses before four separate observations. Retain failures, no replacements. Use the same opportunity criteria, mask diagnostic answers for grading and report denominators separately.
4. Does the player investigate and adapt? Require a fresh two-domain isolation test. Then open E and F once each, at most 80 choices per world. Preserve timing, capture, settlement, off-focus, mute and shutdown guards. Neither previous judgments nor pre-key changes can steer the player. Seal unlabelled visible judgments before joining private receipts. Inspect optional interaction, two related follow-ups and their consequences, repeated ineffective presses, changed affordances and the meaning of Enter at choice and delivery.
5. Compare with [API-funded Astra](Six-Way-Live.md). Report valid choices, deliveries, stops, elapsed generation and capture-to-press median and p90, evidence of inquiry, adaptation, ambiguity and negative results. One world per wording does not establish behavioral equivalence, a causal effect of billing route or general human validity. A plan percentage requires a measured allowance change attributable to this app. Do not convert historical dollars or token totals into hours.

## Safety and stopping

Hold the common simulator locks in chronological order. Use one owner-only study with immutable slots and durable intent before each send. Failed or interrupted attempts count. A stop, uncertainty, auth or quota fault cannot trigger a retry. Buffer through the end of the stream. Validate one completed result and the original grammar before any bridge operation. Preserve ambiguous delivery without advancing history. The existing life, build and total ceilings apply. Give the owner a local stop independent of the worker lock.

Reserve capacity on all affected volumes. Preserve 25 GiB free plus 2 GiB shutdown headroom, a 40 GiB peak ceiling and 6 GiB retention target. Count evidence and disposable work. Only enrolled new disposable paths may retire after writer, ownership, intact replay, quarantine and post-move checks. Never alter older campaigns, existing builds, game sources, personal saves or managed domains. Keep credentials, account data, frames, answers, logs and raw receipts off Git. Only the synthetic pilot, eligible fixed inputs and the two fresh players' public views may go to the authorized model.

## Official basis checked 23 December 2026

* [Personal local projects](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt) and [terms](https://openai.com/policies/sign-in-with-chatgpt-terms/) cover owner-authorized operation and control. The local simulator is the client. Codex credentials and account files are out of scope.
* [Sign-in](https://developers.openai.com/siwc/token-sharing-open-source/sign-in), [sessions](https://developers.openai.com/siwc/token-sharing-open-source/profiles-and-sessions) and [issuer discovery](https://auth.openai.com/.well-known/openid-configuration) define registration, callback, verification, refresh and revocation.
* [Catalog and inference](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference), [preview limits](https://developers.openai.com/siwc/token-sharing-open-source/preview-limitations) and [errors](https://developers.openai.com/siwc/token-sharing-open-source/errors-and-recovery) define the public route and transport differences. Documentation alone does not establish model availability or support for every v4 field.
* [App limits and credits](https://help.openai.com/en/articles/20001542-using-your-chatgpt-plan-in-other-apps-and-sites) and [plan consumption](https://help.openai.com/en/articles/12642688-chatgpt-rate-card-for-plus-pro-and-business) describe a shared allowance. The simulator cannot establish the account's credit setting from a successful generation. The owner checks it before the first inference.

## Operator reference

The [installation](../README.md) includes the optional macOS environment. `python3 -I -B run_subscription.py status` reads the private attempt journal without opening Keychain. Historical verification is a separate `parity` command with writes and network blocked. A generation requires an explicit stage and `--use-plan` using the optional interpreter. The permitted fixed stages are `pilot`, `silent` and `question`, in that order. Each has one seal. Do not repeat a failed intent, remove a stop file or create a replacement assignment. No cap extends beyond 12 hours from the first pilot intent. Time spent waiting for human sign-in precedes the experiment clock.

The per-stage local page includes a stop button. A new page opens when another stage begins. The independent terminal command from Tools/PlayerSimulator is `python3 -I -B run_subscription.py stop`. It permanently blocks new requests and keyboard actions. Pending network work may take up to the request timeout. There is no refund or redelivery.

## A1 · owner-approved amendment after the first pilot

The owner explicitly approved [A1](../plans/astra-subscription-a1.json) after the 400 on `prompt_cache_options`. Preserve the original pilot, original plan, reference proofs, account, elapsed-time origin, watermark and all limits. The only additional wire change is removal of that one field. Compute every original body first. Reconstruct it again from the amended body plus the original cache object. The provider controls caching. Repeated requests may have different costs and timings. Neither availability nor equivalence of caching is assumed.

The single registration event binds the rejected receipt to the amendment digest. A fresh synthetic pilot is the only next slot. It uses the same images and schema. A successful completion allows exactly the original eligible 30 silent and four neutral draws, followed by one isolated E and one F life of at most 79 choices each. This gives a maximum of 194 attempts including both pilots. The final slot of the original 195 is unused. Compare delivery timings over the common 79-choice horizon. Keep full historical outcomes separately. A subsequent rejection never grants another amendment.

## Reproduction and review

Work from the [installed environment](../README.md) on the recording Mac. The following commands do not contact the provider, read tokens or start a game.

```sh
python3 -I -B run_subscription.py parity
python3 -I -B run_subscription.py reference
python3 -I -B run_subscription.py status
python3 -I -B run_subscription.py verify
.local/astra-auth/bin/python3 -B -m unittest discover -s tests -p 'test_subscription*.py'
```

A successful verification means the evidence is internally consistent. Check `valid`, `failed`, `outstanding` and `sealed` separately. The historical checker always verifies original and amended bodies. Keep the output private.

For a completed collection use `answers` to review observations without condition labels, then the one-time `grade` command with a private JSON object on standard input. Follow the [original diagnostic criteria](Six-Way-Protocol.md#pre-registered-interpretation-of-the-stateless-questions). `compare` reports the four conditions with joint exclusions. After both lives close, `visible` supplies unlabelled local replay paths. `observe r01` and `observe r02` each accept an object keyed by visible step number, with notes as values. `join` requires both seals. It verifies the key receipts and creates review pages in the study's records directory. `report` compares the common windows. Never insert reference notes into fresh judgments. No observer command invokes a model. A failed stage must remain unsealed.

Build and play require a verified pilot, sealed static stages, graded observations, confirmed owner controls and explicit `isolate --use-plan` followed by `live --use-plan`. They use only the new registration, run in sequence and refuse a repeated start. Do not invoke them for a stopped study. The simulator keeps the private receipts, attempts, frame links, build inventories and observations out of version control.

## D1 · owner-approved diagnostic

After A1 stopped without a verified completion, the owner explicitly approved one new diagnostic slot with [two fresh synthetic frames](../plans/astra-subscription-d1.json). Keep the same Astra slug, account, schema, history, effort, detail and A1 body. Continue to omit the rejected cache field. Only the synthetic images differ. Retain both failed pilot receipts and the original timer. Maximum exposure is three pilot attempts, 34 fixed requests and 79 decisions per life, exactly 195 attempts. No further pilot slot exists.

### Reading the response audit

The `transport` section of `verify` counts receipts and valid responses separately. It groups model, content type, effective cache mode when returned, echo comparisons and positive, zero or unknown cached-input counts for valid responses. It reports generation times including successful stops. The live comparison uses delivered actions and key-down samples separately.

Check the complete stream against the [Responses event reference](https://developers.openai.com/api/reference/resources/responses/streaming-events). The input field in its completed example is empty. Treat this as no echo of prompt or image bytes. A nonempty conflicting echo, unexpected tool, inconsistent item ID, disagreement about completed output text or duplicate result blocks delivery. Explicitly distinguish a successful post with two input images from proof of how the provider processed those images.

## D2 · owner-approved reader checks and revised allowance ceiling

The owner authorized up to two fresh pairs, initially with two 78-choice lives to fit 195 attempts. Before registration or sending, the owner raised the inclusive ceiling to **500** and delegated routine allocation decisions. [D2](../plans/astra-subscription-d2.json) therefore restores the original 80 choices per life to match the closed API reference. Retain 30 silent choices, four probes, the three prior failures, the same identity, limits on time, disk and API spending, the same A1 model settings and the unchanged game. No additional worlds. The registered maximum is 198 with first-check success or 199 if both checks are needed. Unused allowance supplies no additional assignments.

Register the first reader check only against the exact stopped D1 receipt. Stop checks at first success. The spare requires a distinct read or framing failure and separate registration against its receipt. It is never a route around a quota, authentication, setting change, user stop, valid choice, invalid player command or missing response receipt. Preserve all counts and the original 12-hour clock.

## Reading the closed comparison

Collection and both visible reviews are closed. The operator sequence above records provenance. Use only the read-only checks for review. `status` reports `collection_closed` independently of an operator stop. A completed study normally has no stop file.

* `verify` checks original inputs, the new journal, registered conditions, static seals, grades, build retirement, live audit and both private pages. Compare per-group known token totals and measurement counts against the entire ledger. The cumulative grant is an upper bound. It adds no new slots.
* `compare` gives the paired and unpaired fixed actions with separately graded neutral answers. `report` recomputes the common 80-decision comparison and independently reads all four lives for the recount. Launch duration spans the two launch journal timestamps. Host decision timing covers the call to the adapter. Key age is measured entirely on the game clock.
* For each life in `recount`, use `quiet_steps` to find adjacent repeats with no sampled effects or panel transitions. Compare decision, pre-key and result. `same_current_view` groups the current PNG by exact saved byte hash, retaining the number of distinct previous images and recent-action windows. The first step has no previous image. These checks are exploratory and use delivered actions only.
* For each dialogue Enter, `dialogue_band_changes` checks for any changed RGB value at x in [370, 570) and y in [500, 544) or [622, 656) on the 1280 × 800 images. These are the two centered footer locations seen during review. The check was added **after** reading the actual command labels. It can include unrelated animation, miss a different layout or miss a change after the last sample. It neither reads the text nor establishes intent. Use the replay to check every Enter, including unchanged regions. No band, result, historical choice or investigator measurement goes to Astra.
