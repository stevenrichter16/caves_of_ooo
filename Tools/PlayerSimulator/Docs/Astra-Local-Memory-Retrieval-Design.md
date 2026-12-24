> **DEFERRED DESIGN ONLY · Do not implement or test this proposal until Steven explicitly asks.**
>
> This includes local scoring, personality-dependent retention and every proposed comparison below. Do not begin any of them when the current study ends.
>
> Reading, fetching or merging this file grants no permission to change a runner, install a model, access an account, launch Unity or send requests. This idea adds no prerequisite to the [first Phase 4 study](Phase-4-Live-Plan.md). Its plan, budget, controls and stop conditions remain unchanged.

# Remembering an earlier discovery with Astra and a local model

**Caves of Ooo · Player Simulator · Future design**

Original reference revision [4f51117f5](https://github.com/stevenrichter16/caves_of_ooo/commit/4f51117f54e3579c3ba0c32c136241578450698d)

Could a player who once saw a frost tonic affect two figures remember that experience much later, when two enemies stand together at a ford? Could the same player remember a bystander getting caught in the splash, yet ignore both memories when shopping for carved figures?

The proposal keeps Astra’s two existing roles in the Phase 4 plan. During an update, Astra would also briefly describe what it noticed on the resulting screen. On the next turn, Astra independently chooses an action. A small text embedding model on the Mac helps the simulator find earlier experiences that resemble the new situation. The player remains free to disregard them, try an experiment or draw a mistaken conclusion.

## Why this is worth considering

The [offline competition results](Phase-4-Memory.md#competition-results) separate three questions.

| Question | What happened in the synthetic tonic exercise |
|---|---|
| Did the memory survive? | With 32 slots it survived 24 intervening observations. After 36, all five configurations had evicted it. |
| Did the player receive it? | After 24 observations with 32 stored and three recalled, recency ranked the note 26th. An exact match on “figures” moved it to second. The same rule retrieved it for carved figures and missed “adjacent enemies at a ford.” |
| Did it improve play? | The 252 artificial choices used a deliberately blind substitute. Its behavior changed even in the unrelated market. That exercise could not measure Astra’s ability to use the memory. |

The [Phase 4 ranker](../phase4/retrieval.py) takes words from accepted quotations of the latest presented result. It falls back to recency when nothing matches. In context mode it gives a matching observation one point as a rough indicator of consequence. A comparison of the new score would replace that point to avoid counting the same observation twice. Two separate problems could limit its usefulness. A player may notice a visual relationship without quoting text, or describe a familiar situation in unfamiliar words. A better text search alone cannot recover a cue that was never supplied.

## One turn in the proposed design

1. **Choose.** Astra gets the permitted views, up to eight recent inputs and a short, frozen list of recollections. It returns one action, pause or stop. The game controller independently confirms what happened. A stop or ambiguous delivery cannot generate a new experience.
2. **Observe.** In the existing, separate update request, Astra sees the permitted before and after views, the confirmed input and the same recollections. A future version of the [update contract](../phase4/contract.py) would allow a short description of the result screen alongside zero or more belief edits. An empty description is valid.
3. **Store.** The simulator applies validated edits once. The local encoder converts each new or revised active belief into a vector, a list of numbers representing its meaning. It reuses unchanged vectors and drops obsolete ones. Each vector belongs to one life and one belief revision.
4. **Retrieve.** The same local encoder converts the short scene description into a query vector. The simulator compares it with the active belief vectors, ranks the candidates and freezes the next list. On a first turn with no previous update, or with no usable cue, the comparison uses the declared fallback.
5. **Choose again.** The next action request contains the selected beliefs in their original player wording, with uncertainty and contradictions intact. Astra sees neither the ranking nor an experimenter's preferred move. The [turn controller](../phase4/play.py) would keep the same ordered slots through that decision and its update.

This fits one selection and one update per settled tap or pause. **No third Astra request is proposed.** The extra description can still cost output tokens, time and attention. A different update prompt can also change what Astra learns. Those effects need separate measurement.

### A visual cue without a suggested solution

An illustrative extension to the update reply might look like this.

```json
{
  "edits": [],
  "scene_cues": [
    "Two figures stand side by side near the crossing.",
    "A third figure is one step behind them."
  ]
}
```

The cue describes what the player thinks it sees. It expires after ranking for the next decision. It does not create a belief. If team membership, distance or identity is unclear, the description can express uncertainty or omit the detail. A visible quote and an unverified visual impression retain different evidence labels. The existing rules for accepting a stored claim stay in force.

There is no request to identify a tactic, list useful memories or explain a hidden cause. A cue such as “use splash damage but protect the ally” would supply the decision. The scene description stays out of the next action prompt so its only intended influence is through which memories return.

## How local selection could work

The proposed comparison would keep **32 stored beliefs and three recalled** throughout. For that small set, a direct scan of the active vectors is sufficient. No separate database or second gameplay agent is needed.

- **Recency** favors recent use or revision. It provides the existing ordering when a cue is absent or too weak.
- **Relevance** estimates how well the cue fits each memory. Cosine similarity compares the directions of the two vectors. A high value is a retrieval signal, never a probability that a belief is true. Exact matches can remain useful for distinctive item names.
- **Significance** gives a small advantage to a consequential past experience when it is already relevant. This is an optional later experiment, independently switchable from semantic matching.

One candidate policy would rank by relevance, let significance break close matches above a minimum relevance threshold, then use recency and stable IDs for ties. Thresholds and the definition of a close match would be chosen on development scenes and frozen before evaluation. Duplicate versions of one experience should not consume the entire recall window. A weak or missing cue returns to recency. A missing model or incompatible index is a recorded configuration failure.

Only selected public recollections count toward the existing 4,096-byte memory limit. A valid selection must fit that limit. A private replay record would retain the cue source, model revision, ranking settings, selected belief revisions and order. Replay should reconstruct the original request from the recorded selection even if a later machine ranks a near tie differently.

## Significance retrieval in practice

**How much did this experience matter to this player when it happened?** A costly mistake, a narrow escape, an unexpectedly successful experiment or strong evidence against a prior prediction could earn extra weight. A positive discovery can matter as much as a loss.

Consider three hypothetical moments in one life.

| Moment | What the player could observe | Proposed effect |
|---|---|---|
| A tonic shatters | A nearby villager freezes too. The player had expected only one target to be affected. | Remember the surprising outcome with its uncertainty. The player may still be wrong about the cause. |
| Much later at a crossing | A bystander stands close to two opponents. Two old memories are similarly relevant. | The unexpected bystander incident can outrank a routine note about seeing clustered enemies. Astra could reposition, throw anyway or walk away. |
| At a market | Carved figures stand together on a shelf. | If the situation lacks a meaningful connection, the incident gets no importance bonus. A false match here is a useful failure to record. |

### A local estimate of significance

**Start with rules on the Mac.** The [update contract](../phase4/contract.py) and [memory validator](../phase4/memory.py) already capture evidence for some of these judgments. A local scorer could use the accepted edit and the prior version of that same active belief. This part needs no additional Astra fields, embedding model, extra request or access to Unity. Astra still supplies the ordinary memory update. The separate semantic search proposal above can be evaluated independently.

A first rule could award one point for each distinct signal below, once per experience.

| Signal | Evidence that qualifies | Common false positive to exclude |
|---|---|---|
| Surprise | An accepted `failed prediction` revision links a prior prediction to a later result that weakened it. | A guess made after seeing the result, a generic conflict or a repeated contradiction flag. |
| Consequence or discovery | An accepted `after` quotation explicitly reports a concrete outcome such as acquiring an ability, losing the last dose of a remedy or affecting a bystander. Use a small, versioned set of positive and negative outcome patterns. | A tooltip describing a possible effect, a negation, an item name, a stale log line or a dramatic word in dialogue. |

Zero points means **ordinary**, one **notable**, two **major**. A surprising discovery can qualify as major just as a costly mistake can. The two points require separate grounds, even if one result supplies both. For example, a prediction that only the target would freeze, followed by an accepted failed prediction citing a new message that a bystander also froze, would qualify. Without the earlier prediction, the same message earns only the consequence point.

The scorer would record missing or ambiguous evidence separately and award no point for that signal. A visual impression alone might support a reported prediction failure while leaving the consequence unverified. An accepted quote is evidence of visible wording. It cannot establish that the player understood the message or correctly inferred the cause. A familiar line with no evidence of a fresh event gets no new credit. Repeated keys, repeated retrieval, model confidence and the evaluator's knowledge never add points.

**Scoring belongs to the experience.** Only an accepted `learn` or `revise` edit with fresh supporting evidence can supply new credit. Keep a private reason and evidence reference attached to the active belief. Preserve contrary evidence and recompute on a material correction so an obsolete theory cannot keep its old priority. The next decision sees the ordinary recollection with its original uncertainty. The label, personality weights and scoring explanation stay private. The scorer cannot add a belief or search the archive.

A rule can miss a quiet discovery, a close call shown only visually or the disappointment of losing progress on a long pursuit. Goal investment would need a previously recorded player goal and visible evidence of progress or loss. A personality by itself cannot establish excitement, fear or frustration. Leave those judgments open where the inputs are silent.

If the rules miss many paraphrases, a **small local text classifier** could later classify the same permitted evidence with an option to abstain. Compare it against the rules before adding it to play. If broader context is the issue, a separate comparison could ask Astra for a grounded rating in its existing update. Neither approach can recover an event the player never observed.

## Personality-dependent retention

**Retrieval chooses what comes to mind now. Retention chooses what survives when the store is full.** The first significance comparison would change retrieval alone and leave eviction untouched. The retention proposal below is an independent, later experiment. It would give some experiences a temporary advantage during eviction, with the same 32 spaces and three recall slots for everyone.

A small profile fixed before a life could favor one kind of already notable experience. The following are hypothetical preferences, independent of character class. Each player could notice exactly the same events.

| Player preference | Experience that might last longer | What would earn no extra time |
|---|---|---|
| Experimentation | A grimoire visibly unlocks an unfamiliar ability. | A book title on a shelf. |
| Survival | A previously tried remedy visibly ends a dangerous condition. | Mention of the remedy in a shop. |
| Protecting others | A nearby villager is visibly affected during an attack. | A villager simply stands nearby. |
| Neutral comparison | Only the shared significance rule applies. | No category receives a personality bonus. |

In this comparison the only effect of a profile would be on how long a memory survives. It would supply no extra facts, alter no confidence labels, dictate no tactics and add no weight during retrieval. A surviving incident still needs a relevant cue to receive the significance advantage during recall. The market example remains a useful check.

### A bounded example

One illustrative policy would measure age in decisions since the last reported use or revision. At overflow, subtract a temporary allowance from each age, with a floor of zero. Evict the belief with the greatest adjusted age, using the existing recency order and stable ID for ties.

- Ordinary, notable and major experiences would start with 0, 8 and 16 decisions of allowance respectively. A matching preference could add four once to a notable or major event. The same accepted evidence must support the category. An uncertain category earns no extra time.
- The allowance would shrink by one every four decisions since the qualifying evidence, down to zero. Reading the note or reporting a use cannot restart that clock. An explicit `forget` removes it immediately.
- A revision with a fresh qualifying outcome could replace the allowance. Bonuses never stack. On removal, the local index loses the note and its scoring metadata. The private replay history cannot restore it to the player.

For example, suppose an unused grimoire discovery is 20 decisions old and notable. Its allowance has fallen from eight to three for the neutral player and from twelve to seven for the experimenter. Its adjusted age is therefore **17 versus 13**. If all other notes are routine and the oldest is 15 decisions old, the neutral player loses the grimoire memory and the experimenter loses the routine note. Both still have the same number of slots. The example illustrates a tradeoff. The displaced routine note might have been useful.

These numbers are uncalibrated examples. Even a major discovery loses its protection within 80 decisions without fresh evidence. The [Phase 4 design](Phase-4.md) has no personality manager. This proposal adds no such requirement to the live study.

## How a future comparison could isolate the benefit

The [existing Phase 4 work](Phase-4.md) remains the starting point. The following comparisons are ideas for a separately authorized study.

| Comparison | Question it could answer |
|---|---|
| Existing lexical retrieval versus semantic search over the same accepted quotations | Does matching meaning help with paraphrases when the evidence is identical? |
| Lexical versus semantic ranking on the same frozen Astra scene descriptions | Does the local model add value beyond getting better descriptions? |
| Semantic search using quotes alone versus quotes plus short visual descriptions | Can a visual observation help when the game supplies no useful text? |
| Identical semantic candidates with significance off versus on | Does a consequential memory return in relevant situations without intruding elsewhere? |
| Unchanged recall versus withholding the relevant note versus withholding a comparable unrelated note | Does access to the memory change the selected action specifically where it matters? |

For the last comparison, each withholding removes the designated note and aliases without refilling the slot. Repeated unchanged decisions estimate ordinary variation. The visible situation, resources, recent inputs, recall budget and model settings stay matched. The early evidence must have left both views and the recent input window. A repeated hint restarts the delay.

Useful cases include the ford, a nearby bystander, carved figures, an unrelated market, a purely visual group and an empty cue. A separate positive case could test recalling a prior successful interaction with an unfamiliar container. A crowded scene can reveal whether three slots are enough. Keep evaluation scenes separate from tuning examples.

Report cue availability, missing or evicted beliefs, relevant omissions, false matches, actual prompt inclusion and selected actions separately. A memory reaching the prompt does not establish that Astra used it. A selected key needs a verified game consequence before it counts as successful play. Include latency, output size, local memory use and occasions where extra recall distracted the player.

### What would make local scoring sufficient?

The first useful check would be a small set of held-out, player-visible examples with independent judgments made before seeing scores. Include routine pickups, discoveries, losses, misleading text, purely visual results and the same outcomes expressed in different words. Mark ambiguous cases explicitly. Compare missed consequential events, false promotions and how often evidence was insufficient. These judgments belong to evaluation only.

Three separate comparisons would identify where a difference arose.

1. With storage fixed, compare the existing relevance policy, the same policy without its observation point and the policy with local significance replacing that point. Track the memories displaced as well as those promoted.
2. With retrieval fixed, compare ordinary eviction against the decaying allowance under a neutral profile. With the same sequence of discoveries, check what survives after 5, 12, 24 and 36 other observations and after the allowance expires.
3. With identical experiences and capacity, compare neutral and contrasting profiles. A preference should change some relevant borderline cases while leaving unrelated cases alone. Check explicit forgetting, corrections, empty cues and whether a once-significant mistake crowds out newer evidence.

A synthetic sequence can isolate eviction without any model calls. Recorded updates that depend on a numbered recall slot are only valid while that slot still refers to the same belief. A changed list can change the next action and update. Claims about gameplay need separately authorized decisions.

**Keep the rules if they catch the important cases across unfamiliar scenes, rarely promote distractions and perform comparably to a more expensive alternative where one has been evaluated.** Agree on tolerable misses and false promotions before comparing results. If the rules fail mainly on missing observations, improving the evidence available to the player is the first question. A difference between profiles alone cannot establish human realism.

All retrieval inputs come from the same player's permitted experience. No unrestricted screen, omniscient caption, hidden game state, other life, evaluator label or solution enters the index. The local model processes text only. Neither validation nor ranking may silently repair a player's mistaken theory. The local index and derived vectors stay within that life’s private storage boundary.

**Decision to revisit later.** If useful cues rarely arise, investigate perception first. If cues exist but paraphrases fail, semantic retrieval is the direct comparison. If equally relevant memories compete, significance is worth testing. If meaningful experiences disappear before a relevant cue arrives, compare retention policies. If the right recollections already reach Astra, investigate its choices before increasing storage or adding another model.

## Background

- [Sentence Transformers · Semantic search](https://www.sbert.net/examples/sentence_transformer/applications/semantic-search/README.html) explains vector comparison for text retrieval.
- [Park et al. · Generative Agents](https://arxiv.org/html/2304.03442v2) explores recency, relevance and importance in memory retrieval. The proposed relevance threshold and significance test above are specific design choices for Caves of Ooo. Their value for human-like play remains an open question.
