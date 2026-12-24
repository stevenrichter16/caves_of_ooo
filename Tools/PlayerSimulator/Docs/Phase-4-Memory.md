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
