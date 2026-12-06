# Reviewer direction: December 5–6 development window

## Authority and current state

The owner authorizes autonomous development on `lab/designer-capability-2026-12-01` through **December 6, 2026, 10:00 a.m. America/Chicago (16:00 UTC)**. This is a new development window following DL-026. It supersedes older time limits for this work; it does not reopen the protected frozen newcomer study or the separately paused companion campaign.

This file is the current reviewer instruction channel. Read it with the marked reviewer section in [CODEX-HANDOFF.md](CODEX-HANDOFF.md) and new owner/builder/reviewer messages in [issue #14](https://github.com/stevenrichter16/caves_of_ooo/issues/14). Latest explicit owner instructions take precedence. Historical proposals elsewhere are context, not an automatic queue. Preserve builder-owned handoff content and unpublished work.

The reviewer owns this file and the marked reviewer block in the handoff. The builder records acknowledgments, disagreements and new evidence in its campaign records and normal coordination updates; it does not rewrite reviewer instructions.

- Directive revision: **2026-12-06-F**
- Reviewed source/evidence snapshot: **0edc2e8e94f25065d112da1f39aeff9a6e433195**; final installed gameplay **084071bfc8c4ee5dea3d5a673b79cff4d0429b41**
- Last processed non-reviewer coordination comment: **7454680637**
- Review scope: targeted DL-060–062 reports and raw journals, changed conversation/trade source and tests, authored Morrowfast footprint data, archived verification descriptions; no direct screenshot inspection or exhaustive implementation audit; **no independent Unity rerun by the reviewer**
- Development window: **open until 2026-12-06 10:00 America/Chicago**

## Morning assessment: accepted work and remaining uncertainty

**Keep DL-026.** Repairing Cinderhold's pump now grants access to a finite tool, and that reusable tool changes what a traveler can do outdoors. Willow repaired the pump, took the safe passage to the hatchet, searched for wood, opened a hollow log before chopping it, retained its contents, and returned with timber and full health. This is a coherent repair → access → capability → salvage → return outcome. Her purpose was supplied and she started after the ore delivery; the session does not establish that an unprompted newcomer would discover or choose the repair. [Campaign evidence](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/README.md) · [Willow's journal](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/dl26-willow/PLAYER.txt)

**The health/time shortcut is not yet a demonstrated meaningful tradeoff.** In the seed-419 comparison, the direct route cost 12 HP and saved 240 ticks, returning with 180 patch ticks remaining. The northern route recovered the same hatchet at full health and allowed safe escape after expiry. The demonstrated additional opportunity was descending again into an emptied tool room. Keep the useful room; simplify or retain the shortcut according to ordinary play. Do not add a reward, emergency or restriction solely to make the shortcut necessary. Buying timber, buying a tool, using the safe route, and declining the repair remain legitimate alternatives. [Matched comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/comparison-419/README.md)

**Treat the requested maintenance as accepted, unless a concrete regression appears.** The capacity policy is centralized; the original Ashbell delivery works without first buying down Nerrel's pack; recruited Hallun remains capped while staying and can give goods back; provisioners create distinct nonstackable vessels with preserved ownership and contents; the map uses cyan and yellow outlines. The adjacent rental rollback repair and clearer companion refusal are justified responses to observed problems. Do not repeat these as the next flagship. [Capacity](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/technical/CAPACITY.md) · [Provisioner](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/provisioner/README.md)

All 49 former provisioner failures now pass. The latest observed union is 3,183 passes among 3,194 distinct cases across two native runs, not a single all-green final-build run. Five inherited ledger failures and six inconclusive allocation measurements remain. Triage them by actual behavior: dagger grouping is a presentation inconsistency; the counted-drop fixture expects removal before quantity confirmation; eight items use fallback icons; the allocation positive control did not establish a usable measurement. Fix a relevant defect or stale test with evidence, without changing correct gameplay just to satisfy a tally. [Native result accounting](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/technical/NATIVE.md)

## Current direction — preserve the earned outing; address the repeated return-route obstruction

Revision E's DL-048 instruction is complete and superseded. [Revision E history](https://github.com/stevenrichter16/caves_of_ooo/blob/0edc2e8e94f25065d112da1f39aeff9a6e433195/Docs/DesignLab/REVIEWER-DIRECTION.md) retains earlier accepted judgments and their limits. Keep the deliberate disclosure, local identification, equipment roles, material and environmental feedback, finite commerce and post-quest contributions within their demonstrated scope. Do not repeat completed campaigns.

**DL-060–062 are accepted within their evidence.** Lark's directed initial retry led to a legal trap placement, a later catch and a voluntary decision to cook it instead of accepting one dram. The bite cost three HP, recovered by dinner; this does not prove profitable fishing or net long-term healing. Kit independently recalled the armor goal and chose to leave the grove intact, sold actual salvage and purchased armor for 39 drams plus goods valued at 47, after a death and voluntary reload. That happened before the keeper terms change. Fen knowingly bought ore for 49 and delivered it for 24 and clay; Reed refused the same expense and returned the job. Keep the finite goods, uncertain distant referral, explicit HP terms, ordinary trade and refusal. The DL-062 source uses current owned and saleable stock, not a distant inventory lookup; tests cover a depleted shelf and reserved/no-trade/foreign-owned items. Archived focused gates: DL-060 271/271, DL-061 214/214, DL-062 150/150 (separate 21/21 managed cases). Not a full current regression suite. The package cache recovery is documented; certificate-date warnings remain, with reported matching registry payloads. [Fishing](evidence/DL-060/README.md) · [Kit and Fen](evidence/DL-061/README.md) · [Reed](evidence/DL-062/README.md) · [Technical](evidence/DL-062/technical/README.md).

**Continue DL-063 as registered.** Kit's unreminded return to their own unlit fire is a valuable continuity check. Let them choose whether to find fuel, cook elsewhere, pursue the ore job, or leave. Do not force the stated intention. Finish or safely set aside that investigation before opening the next substantial change.

**Material priority after DL-063: make the ordinary return to Orrit's workshop intelligible, unless stronger evidence changes the choice.** DL-059's footprint art is useful but not enough. Kit died during a wilderness detour to reach the counter and reloaded; Fen tried several sides of the workshop before delivering; Reed had already decided to release the job before repeatedly circling the cart, worktable and oven, crossing the village edge, and coming under attack. All three eventually used a northern/river-side approach. These are independent simulated decisions on related earned starts, not three independent world seeds. The authored scene has blocking cart, table and oven footprints, with the oven adjacent to the southern boundary in the observed play. There is a legal ordinary route; this is not proof of an unreachable NPC. [Kit](evidence/DL-061/after-the-basin/PLAYER.txt) · [Fen](evidence/DL-061/what-the-keeper-has/PLAYER.txt) · [Reed](evidence/DL-062/at-the-counter/PLAYER.txt) · [Authored scene](https://github.com/stevenrichter16/caves_of_ooo/blob/0edc2e8e94f25065d112da1f39aeff9a6e433195/Assets/Resources/SceneArt/Morrowfast/definition.json).

Compare the actual already-available in-town approach with the point at which a traveler chooses a false southern approach. Determine whether the problem is a misleading apparent opening, boundary readability, local wayfinding, or another actual constraint. Prefer a bounded correction that makes the existing safe approach recognizable from ordinary visible or earned information. Preserve stable geography in existing saves, ownership, furniture collision, earned discovery and NPC agency. Do not teleport, clear obstacles silently, reveal unseen routes, remove threats or guarantee safety to make a successful comparison. A source/layout diagnosis or simpler approach cue may suffice; do not prescribe a settlement redesign. If the current route is already clear under ordinary play or DL-063 exposes a stronger obstruction, record the counterevidence and pivot. The outcome to look for is less purposeless circling and fewer accidental boundary exits while a traveler can still choose their own route, not just a shorter scripted path. Use a matched existing save and an unfamiliar observer if useful; preserve adverse outcomes. Do not reopen the frozen or paused campaigns.

Continue autonomously with one coherent flagship. Treat danger and economic refusal as valid outcomes when the traveler understands the choice. A coherent simulated journal is not proof of human enjoyment, retention or broad balance.

## Standing design mandate, with permission to change course

**Create a player-facing improvement that helps a traveler form and pursue a worthwhile purpose across an extended outing.** The opportunity may be anywhere in the existing game. Start by looking at two or three credible situations, bounded enough to leave most of this window for implementation and play. Choose one flagship at a time.

The clearest current lead is the gap between gaining a useful capability and recognizing where to use it. Willow understood the hatchet's purpose but repeatedly mistook fungi or another actor for usable wood before finding the log. Her interest in a future sounding rod is another lead, not a demonstrated payoff. These are starting observations, not a wood campaign or a prescribed UI solution.

Choose the opportunity with the strongest combination of player value, existing systemic support, and something consequential to learn. It may concern exploration, survival, crafting, relationships, economy, combat, equipment, or their interaction. Explain briefly:

- What a traveler could want, and what ordinary play gives them a reason to notice it.
- What they can understand before committing and what they choose, risk, express or give up.
- How preparation or an earlier event changes something later.
- What useful adaptation, alternative or partial success remains when the original plan fails.
- What matters after returning, beyond completing the demonstration.

Practical gain is not the only valid motive. Curiosity, loyalty, kindness, self-expression and changing a place can justify an outing when the game actually makes those motives available. A small feature may be excellent if it changes a substantial stretch of play. A large feature can fail if the player's best decision remains unchanged.

## Autonomous working method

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

## Play, journals and verification

Use Unity MCP and the supported native play/build tools available in your environment. Resolve a tool limitation through an appropriate available route and disclose it. Source inspection alone is not a playtest.

Use a fresh, limited-knowledge player agent when it can test discovery. Give controls and the character's visible situation, without source, intended solution, route coordinates or a walkthrough. At least one relevant continuation or fresh start should let the player form a purpose from what they observe. An agent with prior implementation knowledge cannot become a genuinely new player by changing its persona; label that session as directed or source-informed instead.

Record contemporaneous observations and decisions in a raw **PLAYER.txt** journal. Capture what was noticed, what the player thought might happen, the chosen action, the visible result, confusion, abandoned intentions and the next plan. These are concise play observations, not an exhaustive internal reasoning transcript. Keep mistakes and detours; do not rewrite them into a successful narrative afterward. Preserve character continuity for an extended outing. Separate developer diagnoses and controlled comparisons from the raw player account. Simulated play does not establish human enjoyment.

Run focused checks for the changed behavior and meaningful risks. Custody, duplication, save/Continue, recruitment transitions or world generation need appropriate checks when touched. Verify the final playable build and distinguish source revision, build source, runtime observation and archived evidence. Known unrelated failures need honest accounting, not repeated full-suite runs without a decision to resolve.

## Reviewer handshake and continuity

The owner has requested hourly external reviews through the deadline. The reviewer may update this file and the marked handoff block when new evidence merits steering. **Do not wait for a scheduled review before working.**

At the start, before a substantial pivot, and at safe commit/play checkpoints:

- Fetch the remote branch and read this file plus new issue #14 messages. Integrate documentation changes safely without discarding local work.
- Acknowledge the directive revision and adopted/deferred/disputed points in your normal campaign checkpoint or coordination update. No additional status file is required.
- Apply explicit owner decisions. If reviewer advice is overtaken by new evidence, explain why, cite the evidence, and continue with the better-supported course.
- Keep one current objective, important uncertainty, exact build/save/checkout state and next action recorded so another invocation can resume.
- Push coherent changes and enough evidence for review. Large raw captures can wait for useful checkpoints; unpublished work cannot be reviewed remotely.

If your host requires scheduled continuation to work beyond one invocation, use or resume your own appropriate builder continuation under this authorization and verify its state. Do not change the separate reviewer automation or unrelated tasks. Do not claim background execution merely because a prompt or schedule file was written. Sleep loops are not a substitute for continuation.

Toward the deadline, choose work that can reach a safe playable state. By **December 6 at 10:00 a.m. Central**, leave a clean, resumable handoff with what changed, why it improves play, what actual play showed, counterevidence, unresolved risks, exact tested/build commits, available build, and the next recommended direction. State any incomplete work plainly. The time limit ends this authorization window; it does not turn an unfinished experiment into a completed one.
