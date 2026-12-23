# Caves of Ooo · Running the Astra player on a ChatGPT plan

**Design for review · 23 December 2026 · On hold until Steven authorizes implementation.** This document grants no permission to authenticate, spend allowance, upload recordings, launch games, change branches or start background work. Keep Campaign 2 and the Qwen–Gemma study on hold.

## What we want to reproduce

Keep Codex as the engineer. Let the existing local Python simulator run the game and ask Astra for one action at a time through its own **Sign in with ChatGPT** connection. This isolates the player from the engineer’s repository, prior observations, chosen tactics and conversation history. A long-running Codex session can still be valuable for guided investigation. It answers a different question about player behavior.

The baseline is the Astra portion of the [closed six-way study](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/Docs/Six-Way-Findings.md) at simulator revision `e7e666576b1c6352f5cc776b4f90214c0138d09c`. The [plan](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/plans/six-v4.json) pins game revision `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d`. E used the original instructions and F used the revised instructions. Both delivered 80 choices, at a combined historical API cost of $4.060280 for live play. The historical cost gives no conversion to plan allowance.

**Success means the player gets the same visible evidence and decision rules.** The two transports differ. A matching model name and matching input cannot guarantee identical internal processing, latency, actions or outcomes.

## 1. Preserve the loop

1. Start a fresh isolated life under the existing Unity ownership and save protections. Reuse the [live loop](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/sixway/play.py#L107-L149) and [request builder](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/sixway/design.py#L143-L180). Give the player only its normal view. Keep the neutral `curious` profile and the exact registered E or F text.
2. For the first decision send the current 1280 × 800 PNG. After that send the preceding decision screen followed by the current screen. Preserve the original PNG bytes, combined message layout, original image detail and last eight delivered actions in order. Exclude proposed or failed inputs. Give each turn a fresh request with no continuing thread, tools, planner, extra hints, hidden Unity data or reviewer notes.
3. Ask for `gpt-6.3-astra` with low reasoning effort and the existing strict JSON schema. A legal example is `{"kind":"tap","keys":["B"]}`. Use the existing [reply validation](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/player_sim/player.py) and [keyboard rules](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/player_sim/controls.py) for one tap or permitted chord, pause or stop. Never repair an invalid choice with a guess.
4. Once a response has completed and passed validation, record the choice and deliver at most once through the existing bridge. A stop ends the life without sending a key. Keep the pre-key frame, receipt and settled result. Advance history only after confirmed delivery. Stop on uncertain delivery without replaying the action.
5. Review the unlabelled visible sequence first, seal judgments, then join private receipts. Keep every assigned start, including invalid responses, stalls and quota stops. Preserve the original stopping rules and report any added safety stop.

## 2. Add a separate subscription provider

Use a new, opt-in plan, entry point, usage journal and evidence directory. Share the existing exclusive game and storage locks. Leave the paid [provider](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/sixway/provider.py#L50-L92), [accounting](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/sixway/budget.py), original roster and sealed records unchanged.

| Concern | Required behavior |
|---|---|
| Sign-in | Register the local simulator under its own name. Use the documented system-browser OAuth flow with PKCE and validated callback, identity and plan permission including `chatgpt.tokens.use.direct`. Protect credentials in macOS Keychain. Support disconnect. Never read Codex credentials or log secrets. |
| Account access | With the same authorized connection, inspect `GET https://api.openai.com/v1/models` for the visible slug `gpt-6.3-astra`. If missing, stop. Confirm by successfully completing an image request before launching Unity. |
| Player request | Use `POST https://api.openai.com/v1/responses` with the plan token, an input array, `store: false` and `stream: true`. Omit the old `max_output_tokens: 1024` because this route excludes it. Do not pass a prior response ID. |
| Fidelity | Check original image detail, low effort, strict schema, default service tier and explicit cache settings in a pilot. Record returned model and available usage. Flag unsupported or unverifiable fields. If any requested field is rejected, stop and report the difference before changing it. |
| Completion | Buffer the stream. Require one final `response.completed` with completed status and a single valid result. A successful HTTP status or valid-looking text delta never authorizes input. Stop on error, truncation, refusal, duplicate completion, invalid JSON or invalid controls. Disable automatic retries. |
| Spending | Disable API-key authentication and fallback for this provider, even when `OPENAI_API_KEY` exists. Do not call paid token-count endpoints. Record plan usage separately, and mark missing values unknown. Enforce local request, elapsed-time and disk ceilings. Stop on auth or quota errors. |

Before the first chargeable request disable app credit use. Under **ChatGPT → Settings → Usage → App limits → Manage limits**, set a small limit when the app is listed. I suggest 10% for a pilot if available. A limit below 100% blocks credit use by that app. This can still consume allowance otherwise available to Codex. Obtain explicit authorization for any unattended run, with a visible stop control and a defined end.

Keep screenshots local except for the precise images authorized for inference. Reuse the v4 disk checks, including at least 25 GiB free and the 40 GiB peak ceiling. Check free space throughout. Keep only one copy of each retained frame and avoid redundant video exports. Cleanup must be limited to disposable artifacts created by the new run and recorded in its manifest. Preserve the ten-hour evidence, all existing experiments, current builds and other users’ saves.

## 3. Verify before scaling

**Offline construction check completed here.** I used isolated functions from the pinned simulator and an independently constructed candidate request. I compared the canonical request bodies after accounting for streaming and the removed output cap. All other fields matched in eight cases. The existing [fingerprint](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/player_sim/player.py#L102-L116) checks text, ordered image hashes and schema. Verify the rest of the body separately because that fingerprint omits settings such as model, effort and image detail.

| Prior actions supplied | Retained | Images | E fingerprint prefix | F fingerprint prefix |
|---:|---:|---:|---|---|
| 0 | 0 | 1 | `0b67632e6484fae` | `89fa9f4437b2269` |
| 1 | 1 | 2 | `4181d046ee5faf7` | `320c777ac6e6bce` |
| 8 | 8 | 2 | `5a574a1e035f1b9` | `0bb3b39e74a191f` |
| 9 | 8 | 2 | `fc321003d0706e4` | `5badcb361add9d4` |

Reproduce with the repository images [cutcinder](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Docs/Verification/FirstTenHours/Reed/Roam03-cutcinder.png) as previous and [chestwest](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Docs/Verification/FirstTenHours/Reed/Roam03-chestwestg5296.png) as current. Use the first N taps from `Q, L, Enter, Escape, LeftShift+Comma, LeftArrow, LeftShift+Period, C, Numpad3`. These synthetic histories test assembly. Reversing image order changed all six two-image fingerprints.

Seven simulated event sequences also behaved as expected. Only a completed, valid B tap passed the prototype check. A partial reply, late failure, incomplete response, duplicate completion, illegal double key and duplicate JSON field all produced no action. This tested mock events in memory. The actual network stream parser, account, model access, private recordings and game remain untested.

**Proposed gates for the implementation agent**

1. **Offline only.** Turn these checks into automated tests. Add malformed stream, timeout, refusal, quota exhaustion and ambiguous bridge delivery cases. With authorized read-only access on the recording Mac, reconstruct all 160 original live decisions locally. Require 160 matching input fingerprints and separately compare settings. Never upload the archive for this check.
2. **One authorized request, no game.** Use a harmless two-image fixture and the real action schema. Verify the model, response format, terminal event, accepted settings and plan usage. Disable delivery. Report any difference before proceeding. Confirm missing credentials or a rejected capability cannot reach a paid route.
3. **Fixed screens.** After authorization, mirror the eligible Astra subset with 15 silent draws for each wording, then four neutral probes total after sealing the silent choices. Keep the earlier exclusions. Do not recreate historical HTTP failures or retry to fill gaps.
4. **Live test.** With authorization, run one fresh life each for E and F, capped at 80 decisions each. That is at most 194 study generations including fixed screens and probes, plus the separate pilot. This reproduces the Astra portion only. Keep Qwen and Terra results in the original study.
5. **Report quality.** Compare valid replies, delivered actions, repeated ineffective inputs, independent investigations, quota consumed and capture-to-key median and p90. Compare what Enter meant when chosen with what it meant when delivered. The [original report](https://github.com/stevenrichter16/caves_of_ooo/blob/e7e666576b1c6352f5cc776b4f90214c0138d09c/Tools/PlayerSimulator/Docs/Six-Way-Live.md) recorded Astra at 3.255 s median and 3.870 s p90. Across the study, three of five dialogue Enter actions changed meaning during inference. Treat those intentions as uncertain. One world per wording can demonstrate capability, with more matched opportunities needed to estimate reliability.

## Official references

- [Eligibility for personal projects on a local machine](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt) and [authorization terms](https://openai.com/policies/sign-in-with-chatgpt-terms/)
- [Registration and sign-in](https://developers.openai.com/siwc/token-sharing-open-source/sign-in), [model discovery and inference](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference) and [supported request fields](https://developers.openai.com/siwc/token-sharing-open-source/preview-limitations)
- [App limits and credit controls](https://help.openai.com/en/articles/20001542-using-your-chatgpt-plan-in-other-apps-and-sites) and [shared plan usage](https://help.openai.com/en/articles/12642688-chatgpt-rate-card-for-plus-pro-and-business)

