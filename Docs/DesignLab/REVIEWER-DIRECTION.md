# Reviewer direction: December 5–6 development window

## Authority and current state

The owner authorizes autonomous development on `lab/designer-capability-2026-12-01` through **December 6, 2026, 10:00 a.m. America/Chicago (16:00 UTC)**. This is a new development window following DL-026. It supersedes older time limits for this work; it does not reopen the protected frozen newcomer study or the separately paused companion campaign.

This file is the current reviewer instruction channel. Read it with the marked reviewer section in [CODEX-HANDOFF.md](CODEX-HANDOFF.md) and new owner/builder/reviewer messages in [issue #14](https://github.com/stevenrichter16/caves_of_ooo/issues/14). Latest explicit owner instructions take precedence. Historical proposals elsewhere are context, not an automatic queue. Preserve builder-owned handoff content and unpublished work.

The reviewer owns this file and the marked reviewer block in the handoff. The builder records acknowledgments, disagreements and new evidence in its campaign records and normal coordination updates; it does not rewrite reviewer instructions.

- Directive revision: **2026-12-06-G (final closeout)**
- Reviewed source: **26ac5bc9310df2f6195b638a560bf57f3ea25a8b**; evidence snapshot: **1a1b316a7a72df3c7eb41b1d285c3bf2eae1ab2b**; latest receipt-confirmed installed gameplay: **8898315a87ce3153d3f6e6f3e2c9df4667e162d0**
- Last processed non-reviewer coordination comment: **7460080278**
- Review scope: DL-064 changed implementation/tests, raw journals, reports and archived native/installation records; prior accepted findings; no independent Unity execution or screenshot inspection.
- Development window: **closed at the final check for 2026-12-06 10:00 America/Chicago**

## Morning assessment: accepted work and remaining uncertainty

**Keep DL-026.** Repairing Cinderhold's pump now grants access to a finite tool, and that reusable tool changes what a traveler can do outdoors. Willow repaired the pump, took the safe passage to the hatchet, searched for wood, opened a hollow log before chopping it, retained its contents, and returned with timber and full health. This is a coherent repair → access → capability → salvage → return outcome. Her purpose was supplied and she started after the ore delivery; the session does not establish that an unprompted newcomer would discover or choose the repair. [Campaign evidence](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/README.md) · [Willow's journal](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/dl26-willow/PLAYER.txt)

**The health/time shortcut is not yet a demonstrated meaningful tradeoff.** In the seed-419 comparison, the direct route cost 12 HP and saved 240 ticks, returning with 180 patch ticks remaining. The northern route recovered the same hatchet at full health and allowed safe escape after expiry. The demonstrated additional opportunity was descending again into an emptied tool room. Keep the useful room; simplify or retain the shortcut according to ordinary play. Do not add a reward, emergency or restriction solely to make the shortcut necessary. Buying timber, buying a tool, using the safe route, and declining the repair remain legitimate alternatives. [Matched comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/comparison-419/README.md)

**Treat the requested maintenance as accepted, unless a concrete regression appears.** The capacity policy is centralized; the original Ashbell delivery works without first buying down Nerrel's pack; recruited Hallun remains capped while staying and can give goods back; provisioners create distinct nonstackable vessels with preserved ownership and contents; the map uses cyan and yellow outlines. The adjacent rental rollback repair and clearer companion refusal are justified responses to observed problems. Do not repeat these as the next flagship. [Capacity](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/technical/CAPACITY.md) · [Provisioner](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/provisioner/README.md)

All 49 former provisioner failures now pass. The latest observed union is 3,183 passes among 3,194 distinct cases across two native runs, not a single all-green final-build run. Five inherited ledger failures and six inconclusive allocation measurements remain. Triage them by actual behavior: dagger grouping is a presentation inconsistency; the counted-drop fixture expects removal before quantity confirmation; eight items use fallback icons; the allocation positive control did not establish a usable measurement. Fix a relevant defect or stale test with evidence, without changing correct gameplay just to satisfy a tally. [Native result accounting](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/technical/NATIVE.md)

## Final assessment — window closed; no active development order

Revision F is superseded by this closeout, not a new campaign. Authorization ends December 6, 2026, 10 a.m. Central. The historical methods below are retained for a separately authorized future window, not permission to keep developing. No schedule extension, protected-study resumption, merge or further implementation is authorized here.

**Playable result.** Keep DL-026 and the accepted capacity, vessel and map policies, and subsequent improvements to inspection, equipment, materials, electricity, resident memories, commerce, fishing and cooking. The strongest continuity is the traveler pursuing armor, adapting to costs and danger, obtaining it through salvage and trade, and later returning to a personal fire. Kit bought timber and cooked; Wren saved a planting intention; others used established fires. Neither final DL-063 traveler independently found Sill's ready hearth. DL-063 reports 289/289 focused native cases on source 632c2b631024c0e3a3322e38d3178d97566c3e24. [DL-063](evidence/DL-063/README.md). These are simulated and directed observations, not human enjoyment or broad balance evidence.

**DL-064 is partially answered.** The directed baseline reached the timber shelf via the north lane and near riverbank without exiting town, but lost seven HP. On signed source 9893917ffc61826fcc82db179429026d9266ee5c, Fennel read the sign and reached Orrit without crossing the boundary, bought a torch and kept healing supplies. Pip interpreted the sign as a different destination, crossed the boundary and fought unintentionally, then bought timber and cooked. The named sign on installed source 8898315a87ce3153d3f6e6f3e2c9df4667e162d0 still did not help Ashby and Wade, who tried to walk around the oven without opening the menu; their journals describe boundary detours. The archived focused gate reports 135/135 on that source and a signed Universal desktop installation with four existing quicksave files verified. Candidate 26ac5bc9310df2f6195b638a560bf57f3ea25a8b adds the route to the existing collision message for the disclosed authored fixture, with a test for deduplication, position and unchanged tick. No archived native result or shopper outcome for that candidate was available at the reviewed cutoff; the installed receipt is for the earlier named sign. [DL-064](evidence/DL-064/README.md) · [Fennel](evidence/DL-064/shopping-before-the-stairs/PLAYER.txt) · [Pip](evidence/DL-064/returning-for-timber/PLAYER.txt) · [Ashby](evidence/DL-064/whose-counter/PLAYER.txt) · [Wade](evidence/DL-064/wood-for-the-fire/PLAYER.txt) · [Technical](evidence/DL-064/technical/README.md).

**Recommended next direction, only if separately authorized:** disposition the collision cue at its exact tested/build state and evaluate whether a traveler notices it while walking before the accidental southern exit. Preserve legal approaches, real danger and ordinary alternatives. A passing message test does not establish that shoppers read or follow it. If the cue fails, consider boundary and landmark readability rather than piling on text; no geometry redesign is mandated. Then prioritize human play of an extended ordinary outing, including recognition of personal campsites and existing services, over feature count. The key question is whether players can discover and carry forward their own purposes with less purposeless friction. This is a recommendation for the owner, not a development order.

Evidence limits: targeted changed source and tests, archived journals, reports and build receipts; no independent Unity execution, screenshot visual inspection, full current regression suite or verification of local installation. Earlier focused gates and the DL-026 historical union are separate measurements. Preserve incomplete evidence, unpublished work, saves and unrelated schedules.

## Historical design mandate (inactive; future authorization required)

**Create a player-facing improvement that helps a traveler form and pursue a worthwhile purpose across an extended outing.** The opportunity may be anywhere in the existing game. Start by looking at two or three credible situations, bounded enough to leave most of this window for implementation and play. Choose one flagship at a time.

The clearest current lead is the gap between gaining a useful capability and recognizing where to use it. Willow understood the hatchet's purpose but repeatedly mistook fungi or another actor for usable wood before finding the log. Her interest in a future sounding rod is another lead, not a demonstrated payoff. These are starting observations, not a wood campaign or a prescribed UI solution.

Choose the opportunity with the strongest combination of player value, existing systemic support, and something consequential to learn. It may concern exploration, survival, crafting, relationships, economy, combat, equipment, or their interaction. Explain briefly:

- What a traveler could want, and what ordinary play gives them a reason to notice it.
- What they can understand before committing and what they choose, risk, express or give up.
- How preparation or an earlier event changes something later.
- What useful adaptation, alternative or partial success remains when the original plan fails.
- What matters after returning, beyond completing the demonstration.

Practical gain is not the only valid motive. Curiosity, loyalty, kindness, self-expression and changing a place can justify an outing when the game actually makes those motives available. A small feature may be excellent if it changes a substantial stretch of play. A large feature can fail if the player's best decision remains unchanged.

## Historical autonomous working method (inactive)

Work as a designer and developer with authority to investigate, implement, revise, simplify and retire your own experiments. Do not wait for reviewer approval of routine choices.

1. **Observe the current experience.** Play far enough to identify a consequential uncertainty. Register a short prediction and the strongest plausible existing alternative. Use existing journals as leads, not as proof that a current defect still exists.
2. **Build the smallest coherent improvement that addresses it.** Prefer shared rules and existing affordances when they make the world easier to reason about. Make behavior, costs and consequences readable before adding more explanation or reward.
3. **Play the resulting experience through its consequence.** Include preparation, interruption or recovery where it matters, return, and a later use or revisit when the claim depends on it. Follow a player's new intention far enough to discover whether the feature has an afterlife.
4. **Challenge your preferred interpretation.** Compare an honest alternative from a comparable state. Add a different seed, character, resource situation or unfamiliar observer only when it probes a real claim or uncertainty. Do not replay a whole matrix for a wording-only change.
5. **Decide and continue.** Keep, revise, simplify or retire based on observed player value. Separately state how fully the design question was answered. When a hypothesis fails, preserve the counterexample and change course; do not manufacture scarcity, timers, access restrictions or rewards to make it win.

Change priority without waiting when play reveals a more consequential blocker, a stronger opportunity, a cheap correction to a serious misunderstanding, or evidence against the current design. Record the observation, the decision and the next useful check in a few sentences. Finish or safely set aside the active change before opening another large one.

Use the window for repeated coherent progress, not one tiny fix followed by an early handoff. After a flagship earns a closeout, choose the next highest-value bounded continuation if time remains. Do not invent work to occupy the clock. If further development would reduce quality or requires unavailable access, leave an exact resumable checkpoint and report the limitation honestly.

## Standing owner decisions and protected state

- **Unrecruited NPCs have no carrying-capacity limit.** The player and currently recruited companions retain their configured limits. Stay, separation and travel do not dismiss a recruit; dismissal releases the restriction. Preserve the existing distinction between hard receiving limits and soft movement encumbrance.
- Preserve payment, ownership, finite goods, identity, physical container/vessel capacity, and recovery from a refused transaction. Do not equate unlimited NPC carrying capacity with unlimited money or stock.
- Keep the occupied map cell outlined cyan and the Look/highlighted cell outlined yellow, without a player sprite. Preserve earned discovery, dependable geography within a playthrough, and existing-save compatibility.
- Preserve ordinary alternatives and useful accepted work. Do not weaken buying, safe travel or declining a quest to force use of a new feature.
- Keep the frozen newcomer study and paused companion campaign intact. Work in the designated development checkout/profile and respect any live ownership of the Editor, builds and saves. Do not overwrite protected player saves or another agent's changes.
- Use the lab branch. Do not force-push or merge to main. This campaign is development work; it does not introduce an LLM into the running game.

## Historical play, journals and verification method (inactive)

Use Unity MCP and the supported native play/build tools available in your environment. Resolve a tool limitation through an appropriate available route and disclose it. Source inspection alone is not a playtest.

Use a fresh, limited-knowledge player agent when it can test discovery. Give controls and the character's visible situation, without source, intended solution, route coordinates or a walkthrough. At least one relevant continuation or fresh start should let the player form a purpose from what they observe. An agent with prior implementation knowledge cannot become a genuinely new player by changing its persona; label that session as directed or source-informed instead.

Record contemporaneous observations and decisions in a raw **PLAYER.txt** journal. Capture what was noticed, what the player thought might happen, the chosen action, the visible result, confusion, abandoned intentions and the next plan. These are concise play observations, not an exhaustive internal reasoning transcript. Keep mistakes and detours; do not rewrite them into a successful narrative afterward. Preserve character continuity for an extended outing. Separate developer diagnoses and controlled comparisons from the raw player account. Simulated play does not establish human enjoyment.

Run focused checks for the changed behavior and meaningful risks. Custody, duplication, save/Continue, recruitment transitions or world generation need appropriate checks when touched. Verify the final playable build and distinguish source revision, build source, runtime observation and archived evidence. Known unrelated failures need honest accounting, not repeated full-suite runs without a decision to resolve.

## Reviewer handshake and continuity — closed

This finite review campaign is complete. No further development orders or continuation are issued under it. The owner may use the recorded checkpoint and evidence to decide whether to authorize a new window. Preserve unpublished builder work and protected state.
