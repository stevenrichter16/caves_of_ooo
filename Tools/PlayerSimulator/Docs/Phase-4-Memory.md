# Phase 4 extension · How much survives, returns and matters

**Offline.** The existing [4A–4D results](Phase-4.md) and [condition](../phase4/game-v1.json) remain separate. No service, new game run, account or study record. The comparison unit is a decision within one artificial history. These are engineering checks and failure examples.

## One bounded store, two retrieval rules

| Arm | Stored | Recalled | Rule | Isolating contrast |
|---|---:|---:|---|---|
| A | 8 | 3 | Recency | Original |
| B | 32 | 3 | Recency | B versus A for capacity alone |
| C | 8 | 3 | Context | C versus A before eviction |
| D | 32 | 3 | Context | D versus B for retrieval, D versus C after eviction |
| E | 32 | 6 | Context | E versus D for more simultaneous notes |

[Config](../phase4/retrieval.py) version 2 accepts 1–64 stored, 1–8 recalled up to capacity. A maps to the original Phase 4 v1 path, including the original request bytes, state and journal format. Other settings have a versioned header, distinct state hashes and authenticated slot lists. Changing policy inside a life is invalid. The original frozen cognition, role, selector and enrollment files are unchanged.

The [update form](../phase4/contract.py) allows addresses through the configured recall count. A response can make up to three changes even with six addresses. The [player](../phase4/play.py) seals the ordered IDs from the current state at reservation. The selector, update, validation, journal and replay use this one list. Never fill a hole created for a withheld comparison. Forgetting slot one and using slot two cannot move slot six within that batch. A new ranking takes effect only after commit. Prompt memory remains bounded at 4,096 canonical UTF-8 bytes. All stored notes outside the chosen list, revision histories, scores, IDs and private receipts stay out of the prompt. A short life can have fewer notes than slots.

**What can act as a cue.** Only words from a phrase the player itself quoted from the just-settled after-view, accepted by the existing evidence check, enter the next decision's index. No additional call, automatic page transcription, investigator summary, source data, new names, reference labels or search over old frames. The generic stop list excludes common words. Keep alphabetic terms at least three letters long. No synonym engine or stemming. A quotation records a claim of notice, not verified attention. An unquoted image, a prior, the before-view or no accepted update leaves no cue. An older UI can stay onscreen without refreshing it. Misrecognition, narrow vocabulary and no support for purely visual analogies matter here. A future evaluation must measure actual quote availability and omissions separately.

**How to inspect a ranking.** [rank](../phase4/retrieval.py) returns per-note terms, points and the deterministic order. For recency use the original most recent use or revision, then latest experience, then ID. In context mode an age of 0, 1–2, 3–8 or more than 8 gives 3, 2, 1 or 0 points. The same recency order breaks ties. Without a cue or match this exactly reproduces recency ordering.

Only matching notes receive other points. An exact proposition term adds 6, otherwise an association through a cited phrase for that same assertion adds 4. Consider only the four retained revisions. Reported uses add up to 2, and distinct supporting images beyond the first add up to 2. An observation adds 1 as a weak proxy for a noticed consequence. Medium or high confidence adds 1, unknown subtracts 1. A prior contradiction subtracts 2. No rule adjudicates whether the theory is correct or helpful. These small integers are prospective heuristics, with no fit to human data. A vivid but wrong interpretation can remain prominent. A contradicted note can still be useful. Recency eviction stays common across arms. Neither recall nor scoring alone reinforces a note.

## Compatibility and containment

Captured [the pre-extension state](../tests/test_phase4_retrieval.py) at `41c8ba16c`. Ten synthetic observations cross the original capacity. Matched the v1 selection and update wire hashes, head and archive in A. The tests cover maximum lengths, rejecting an over-budget projection, distinct lives, saves, routes and configurations, changes to the selection, wrong slot addresses, replay after the issued reply and after the intent, distinct support and stale cues. Phase 3.5 Standard applies to this offline change. The existing read-only recovery and notification gates still apply. No authority to run a live controller.


## Competition results

Run `python3 -I -B run_phase4.py capacity --offline`. The [matrix](../phase4/competition.py) reuses the [tonic lesson](../phase4/transfer.py), adds eight visible travel transitions and then 5, 12, 24 or 36 recorded observations. Each becomes its own note. Examples include selling wool, repairing boots, an inn with beds and a depleted well. The final cue usually adds another observation. The first two steps were one evolving belief, so the matrix has `depth + 2` potential active IDs. All five arms have identical visible pairs, supplies and recent inputs within each cell. There are 160 primary settings and five crowding checks. Each reaches the real action-only interface with an artificial provider. No delivery, model or native result.

**Earlier tonic rule at the grouped opportunity** · “One frost tonic might reach two nearby figures.” Numbers are retrieval positions. An omitted rank still exists in the store. A dash is eviction.

| Other beliefs | A | B | C | D | E |
|---:|---|---|---|---|---|
| 5 | Omitted 7 | Omitted 7 | 2 | 2 | 2 |
| 12 | — | Omitted 14 | — | 2 | 2 |
| 24 | — | Omitted 26 | — | 2 | 2 |
| 36 | — | — | — | — | — |

- Context used a recorded “figures” cue in a group, a distraction, a possible bystander injury and an injured-companion case. The same cue also retrieved the rule for carved figures in a market. An ordinary market gave no match. “Adjacent enemies at a ford” also gave no match. The latter is a missed association. Neither the synthetic splash nor any retrieved warning established actual damage or understanding.
- With the same image and no reported cue after five other beliefs, E alone sent the lesson by recency. This shows how a larger window can appear more attentive. After twelve none did. One native guide receipt also reactivated an older synthetic weather observation via “east”. Showing the guide without the quote did not. Sharing a direction does not make weather relevant.
- At depth 12 two observations about glass flasks and bottles compete with an association through “Glass shattered” in the original evidence. “Glass beads sparkle” puts the lesson fourth. Only E sends it. The cue could just as easily distract the player. Which information deserves the extra prompt space remains open.
- After 36, a second experience creates ID 38 at step 47 with zero previous uses. It cannot revive the old ID. [Earlier tests](../tests/test_phase4_memory.py) separately verify voluntary forgetting. Every belief can still be forgotten.

### What the action comparison showed

At one intervening observation all five arms offered the target and unrelated note. At twelve only D and E could. A and C evicted it. B retained it outside the window. No artificially restored or replacement note. Each eligible arm used the earlier [36-choice method](Phase-4.md) with identical recent histories in both bridge settings and the market. One same “Glass beads sparkle” observation gives the same cue across the three. The targets are the recorded speculative belief and a recent unrelated statement. This is a sensitivity check, with unequal epistemic status. Match confidence, length and specificity for claims in a real comparison.

Across the 252 choices a deliberately blind substitute repeated the last key whenever any speculative note was present and paused otherwise. With the target removed this reduced repetition from four to zero every time, **including the market**. All seven clusters failed the original rule. There was a change of selected input with no situation-specific evidence of understanding. No actual Astra use, world consequence or human comparison. Separately record prior knowledge, experimentation, refraining, harmful overgeneralization, ineffective repetition, legitimate alternatives and uncertainty.

**Mistake.** In an [artificial branch](../phase4/analogies.py) the player saw an amber tile open and predicted V always opens one. After 12 competing notes it encountered another amber tile. A copy substitute selected V again. The arranged tile stayed closed. The revised note said V might open an amber tile, at unknown confidence. Holding subsequent observations constant, marking the failed prediction demoted it from fourth to fifth. Neither version reached the next three-slot prompt. A ranking difference need not change an action.

**Other analogies.** D returned earlier information for wet enemies, a fragile box after damaging and then opening a chest, and food near another fire. B retained but omitted it. D also missed “Enemies in a stream”, “A delicate coffer” and “A hot stove”. These are invented observations. The [wet-effect test](../../../Assets/Tests/EditMode/Gameplay/Combat/CombatContentAdversarialTests.cs#L556) concerns actual wetness, the [chest test](../../../Assets/Tests/EditMode/Gameplay/Interaction/WorldInteractionSystemTests.cs) concerns available actions and the [cooking tests](../../../Assets/Tests/EditMode/Gameplay/Items/DensityEverydayTests.cs#L126) require appropriate food and proximity. No new native checks here. Do not equate an illustrated puddle with a status, infer that all containers break or assume fires accept all food. Require actual opportunity, handling and outcome checks before interpreting any such play.


### Prompt cost

These are actual UTF-8 lengths from the 33 synthetic decisions per arm. The selector increment includes its memory heading. The update increment compares the identical pair and confirmed input with and without the notes field. The encoded subscription body also escapes the JSON. The pictures and schema for a given comparison are unchanged.

| Arm | Canonical memory bytes, min / median / max | Median extra action / update text bytes | Median extra action / update encoded bytes |
|---|---|---|---|
| A | 506 / 522 / 535 | 589 / 521 | 665 / 595 |
| B | 506 / 522 / 535 | 589 / 521 | 665 / 595 |
| C | 506 / 522 / 556 | 589 / 521 | 665 / 595 |
| D | 506 / 532 / 556 | 599 / 531 | 675 / 605 |
| E | 993 / 1,031 / 1,049 | 1,098 / 1,030 | 1,246 / 1,176 |

In the twelve-observation group E adds 497 text bytes per role over D, 994 together. At an assumed two to four bytes per token that is roughly 249–497 more tokens per pair. This is a sizing range, with no authenticated tokenizer, billing or latency measurement. Do not charge the wire escaping as model text. Recheck actual token counters, elapsed time and stale observations if authorized. No extra service request is needed to rank.

## Growth without more stores

Keep source, scope, event sequence, recall and public projection separate. Later, event references could support episodic recall. Consolidation could link several retained experiences to a semantic rule without erasing exceptions. A witnessed action and consequence could support procedural knowledge. Add spatial cues only from player-recognized landmarks. A future goal feature can refer to remembered commitments and their deadlines. Any later emotional salience should be an independently switchable factor. None requires a separate database now. Do not treat the complete evidence journal as a searchable player memory.
