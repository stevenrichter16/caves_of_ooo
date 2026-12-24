> **DEFERRED DESIGN ONLY · Do not implement or test this proposal until Steven explicitly asks.**
>
> Reading, fetching or merging this file grants no permission to change a runner, install a model, access an account, launch Unity or send requests. This idea adds no prerequisite to the [first Phase 4 study](Phase-4-Live-Plan.md). Its plan, budget, controls and stop conditions remain unchanged.

# Remembering an earlier discovery with Astra and a local model

**Caves of Ooo · Player Simulator · Future design**

Reference revision [4f51117f5](https://github.com/stevenrichter16/caves_of_ooo/commit/4f51117f54e3579c3ba0c32c136241578450698d)

Could a player who once saw a frost tonic affect two figures remember that experience much later, when two enemies stand together at a ford? Could the same player remember a bystander getting caught in the splash, yet ignore both memories when shopping for carved figures?

The proposal keeps Astra’s two existing roles in the Phase 4 plan. During an update, Astra would also briefly describe what it noticed on the resulting screen. On the next turn, Astra independently chooses an action. A small text embedding model on the Mac helps the simulator find earlier experiences that resemble the new situation. The player remains free to disregard them, try an experiment or draw a mistaken conclusion.

## Why this is worth considering

The [offline competition results](Phase-4-Memory.md#competition-results) separate three questions.

| Question | What happened in the synthetic tonic exercise |
|---|---|
| Did the memory survive? | With 32 slots it survived 24 intervening observations. After 36, all five configurations had evicted it. |
| Did the player receive it? | After 24 observations with 32 stored and three recalled, recency ranked the note 26th. An exact match on “figures” moved it to second. The same rule retrieved it for carved figures and missed “adjacent enemies at a ford.” |
| Did it improve play? | The 252 artificial choices used a deliberately blind substitute. Its behavior changed even in the unrelated market. Astra's ability to use the memory remains unmeasured. |

The [current ranker](../phase4/retrieval.py) takes words from accepted quotations of the latest presented result. It falls back to recency when nothing matches. Two separate problems could limit its usefulness. A player may notice a visual relationship without quoting text, or describe a familiar situation in unfamiliar words. A better text search alone cannot recover a cue that was never supplied.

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

The first useful comparison would keep **32 stored beliefs and three recalled** throughout. For that small set, a direct scan of the active vectors is sufficient. No separate database or second gameplay agent is needed.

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

In a later comparison, Astra could mark an experience as ordinary, notable or major in the same update that records it. The simulator would default to ordinary and keep the label out of the action prompt. A higher label would need a reference to a player-visible consequence or a recorded expectation that the outcome contradicted. Hidden damage, investigator knowledge, test success and the designer's opinion of an event carry no weight. Repeated retrieval alone never increases significance. Revised beliefs retain counterevidence. An old mistake can be memorable and still be wrong.

**Recall and retention are different decisions.** This proposal changes which surviving notes come to mind. It leaves eviction unchanged. Once a note has been evicted, even a perfect match cannot bring it back. A future retention experiment could give consequential memories a better chance of surviving, with decay and a finite limit. Searching the private history for forgotten notes would defeat that limit.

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

All retrieval inputs come from the same player's permitted experience. No unrestricted screen, omniscient caption, hidden game state, other life, evaluator label or solution enters the index. The local model processes text only. Neither validation nor ranking may silently repair a player's mistaken theory. The local index and derived vectors stay within that life’s private storage boundary.

**Decision to revisit later.** If useful cues rarely arise, investigate perception first. If cues exist but paraphrases fail, semantic retrieval is the direct comparison. If equally relevant memories compete, significance is worth testing. If the right recollections already reach Astra, investigate its choices before increasing storage or adding another model.

## Background

- [Sentence Transformers · Semantic search](https://www.sbert.net/examples/sentence_transformer/applications/semantic-search/README.html) explains vector comparison for text retrieval.
- [Park et al. · Generative Agents](https://arxiv.org/html/2304.03442v2) explores recency, relevance and importance in memory retrieval. The proposed relevance threshold and significance test above are specific design choices for Caves of Ooo. Their value for human-like play remains an open question.
