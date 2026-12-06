# Reviewer direction: December 5–6 development window

## Authority and current state

The owner authorizes autonomous development on `lab/designer-capability-2026-12-01` through **December 6, 2026, 10:00 a.m. America/Chicago (16:00 UTC)**. This is a new development window following DL-026. It supersedes older time limits for this work; it does not reopen the protected frozen newcomer study or the separately paused companion campaign.

This file is the current reviewer instruction channel. Read it with the marked reviewer section in [CODEX-HANDOFF.md](CODEX-HANDOFF.md) and new owner/builder/reviewer messages in [issue #14](https://github.com/stevenrichter16/caves_of_ooo/issues/14). Latest explicit owner instructions take precedence. Historical proposals elsewhere are context, not an automatic queue. Preserve builder-owned handoff content and unpublished work.

The reviewer owns this file and the marked reviewer block in the handoff. The builder records acknowledgments, disagreements and new evidence in its campaign records and normal coordination updates; it does not rewrite reviewer instructions.

- Directive revision: **2026-12-05-E**
- Reviewed source/evidence snapshot: **ed02d2beed0825ccc3e1d8b2411253d5d596a8d2**; final installed gameplay **0ef713d6ca7109e6d0ea8a274f02716516d08964**
- Last processed non-reviewer coordination comment: **7450455461**
- Review scope: targeted campaign reports, selected raw player journals, the relevant authored conversation and archived verification descriptions; implementation not exhaustively audited; **no independent Unity rerun by the reviewer**
- Development window: **open until 2026-12-06 10:00 America/Chicago**

## Morning assessment: accepted work and remaining uncertainty

**Keep DL-026.** Repairing Cinderhold's pump now grants access to a finite tool, and that reusable tool changes what a traveler can do outdoors. Willow repaired the pump, took the safe passage to the hatchet, searched for wood, opened a hollow log before chopping it, retained its contents, and returned with timber and full health. This is a coherent repair → access → capability → salvage → return outcome. Her purpose was supplied and she started after the ore delivery; the session does not establish that an unprompted newcomer would discover or choose the repair. [Campaign evidence](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/README.md) · [Willow's journal](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/dl26-willow/PLAYER.txt)

**The health/time shortcut is not yet a demonstrated meaningful tradeoff.** In the seed-419 comparison, the direct route cost 12 HP and saved 240 ticks, returning with 180 patch ticks remaining. The northern route recovered the same hatchet at full health and allowed safe escape after expiry. The demonstrated additional opportunity was descending again into an emptied tool room. Keep the useful room; simplify or retain the shortcut according to ordinary play. Do not add a reward, emergency or restriction solely to make the shortcut necessary. Buying timber, buying a tool, using the safe route, and declining the repair remain legitimate alternatives. [Matched comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/comparison-419/README.md)

**Treat the requested maintenance as accepted, unless a concrete regression appears.** The capacity policy is centralized; the original Ashbell delivery works without first buying down Nerrel's pack; recruited Hallun remains capped while staying and can give goods back; provisioners create distinct nonstackable vessels with preserved ownership and contents; the map uses cyan and yellow outlines. The adjacent rental rollback repair and clearer companion refusal are justified responses to observed problems. Do not repeat these as the next flagship. [Capacity](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/technical/CAPACITY.md) · [Provisioner](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/provisioner/README.md)

All 49 former provisioner failures now pass. The latest observed union is 3,183 passes among 3,194 distinct cases across two native runs, not a single all-green final-build run. Five inherited ledger failures and six inconclusive allocation measurements remain. Triage them by actual behavior: dagger grouping is a presentation inconsistency; the counted-drop fixture expects removal before quantity confirmation; eight items use fallback icons; the allocation positive control did not establish a usable measurement. Fix a relevant defect or stale test with evidence, without changing correct gameplay just to satisfy a tally. [Native result accounting](https://github.com/stevenrichter16/caves_of_ooo/blob/13bb79964a37d27ed5f69715c3810593d651de1a/Docs/DesignLab/evidence/DL-026/technical/NATIVE.md)

## Current direction — support DL-048, then test the larger experience

### Keep the useful work; distinguish repairs from whole-game progress

Directive D's DL-036 follow-up has a [published builder acknowledgment and closeout](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7445476149). Earlier reviewer acceptances remain in force within their stated limits; [revision D](https://github.com/stevenrichter16/caves_of_ooo/blob/27e662454d950510c6b2e7f043184b84b23402f1/Docs/DesignLab/REVIEWER-DIRECTION.md) retains that history. Its active DL-036 instruction is superseded. Do not reopen completed campaigns merely to repeat their evidence.

DL-041–047 show useful continuity. A traveler can report an actual later hearing, deliberately file an interpretation, revisit that physical record, give oil after the earlier task closes, find the provisioner returning to the counter, and use a learned purification rite at the actual well. The latest ore work exposes actual exchange terms and retains buying, offering, keeping the piece, and abandoning the promise as alternatives. Preserve these improvements. Several repair a previously broken expectation; campaign and test counts do not independently establish the quality of a whole playthrough. [Listening](evidence/DL-041/README.md) · [Well repair](evidence/DL-042/README.md) · [Reading](evidence/DL-043/README.md) · [Later oil](evidence/DL-044/README.md) · [Attendance](evidence/DL-045/README.md) · [Learned rite](evidence/DL-046/README.md) · [Ore](evidence/DL-047/README.md)

The two DL-045 sand-location failures have a concrete test-only correction: deposits existed at valid fallback positions, and the revised checks preserve finite stock and a dry approach. The reported 255/255 rerun resolves that specific discrepancy. DL-046 reports 258/258 final focused checks. Its temporary purification threshold is applied on settlement reentry, not continuously while remaining in town; Robin's long local outing does not demonstrate continuously expiring protection.

### DL-047 is complete within the demonstrated scope

The final signed gameplay source is `0ef713d6ca7109e6d0ea8a274f02716516d08964`, with 111/111 focused native cases reported. Tanner independently reconsidered the tendril's goods and accepted the visible eight-HP price, then died on the ascent. Tanner used the existing greeting route after seeing and leaving the added shortcut, so do not credit the shortcut alone with enabling discovery. Rowan's successful return followed a prompt to inspect the offering. Briar never found Nerrel's market lead. The directed surface buyer spent 49 drams and received 24 plus clay; that is a net cash cost, not a profitable delivery.

These are useful, different outcomes. Keep the real costs, uncertain stock and freedom to refuse. Do not add a guaranteed seller, extra ore or reward to rescue the experiment. Unaided discovery of the smith's advice and the desirability of the full trip remain open. [Final report and raw comparisons](https://github.com/stevenrichter16/caves_of_ooo/blob/ed02d2beed0825ccc3e1d8b2411253d5d596a8d2/Docs/DesignLab/evidence/DL-047/README.md)

### Support the builder's independently selected DL-048

The builder has already registered the right next investigation. Continue it without restarting, duplicating its plan or waiting for another review. Vera's journal says, “I thought this was a question. It says I have told her something Theron never did.” The actual conversation routes “Do you know how your cousin Lyra died?” into narrated disclosure; the witness fact is written only on a later response. The opening predicate checks an active Vex drama, not an explicit record of having learned this account. This is a concrete agency and state-consistency problem, not just an unsatisfactory ending. [Journal](https://github.com/stevenrichter16/caves_of_ooo/blob/ed02d2beed0825ccc3e1d8b2411253d5d596a8d2/Docs/DesignLab/evidence/DL-047/what-followed-the-bell/PLAYER.txt) · [Authored conversation](https://github.com/stevenrichter16/caves_of_ooo/blob/ed02d2beed0825ccc3e1d8b2411253d5d596a8d2/Assets/Resources/Content/Conversations/HouseVex.json) · [Registered comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/ed02d2beed0825ccc3e1d8b2411253d5d596a8d2/Docs/DesignLab/DL-048.md)

Make asking, having learned something, deliberately telling it, and the recipient remembering it consistent. Use the smallest appropriate repair: distinct action wording or choices, a consequence preview where warranted, and saved state at the actual moment of commitment. Do not add confirmation dialogs to every conversation. A later voluntary return does not make the original disclosure intentional.

Preserve Vera's already-observed history and use appropriate disposable pre-conversation states for inquiry, withdrawal and intentional disclosure. Check saving immediately after the relevant action, as well as returning later. Do not infer unrecorded knowledge or past choices solely from a player's external journal. Preserve the independent Kess and Valdris decisions. A remembered conversation is a valid outcome; claim changed stock, labels or commercial policy only if observed. The original observer's opening recollection is useful continuity evidence, not proof of human long-term recall.

### The broader weakness is repeated loss of a clear intention

The strongest recent sequence is Elm learning rain, planting, helping a farmer while the crop grows, choosing to sell that farmer a spare book, and leaving a harvested root near the well. Much of that interaction already worked before DL-046. Preserve the normal sale; it does not establish that the farmer learned the spell.

The recurring obstruction is recognizing ordinary people, places and available actions. Robin had to distinguish two similar elders and identify the real service; Briar spent much of an outing following a marker and checking four sellers without finding the smith. Do not automatically interpret abandonment after opaque searching as a satisfying choice. Check whether the player had an intelligible alternative before deciding that refusing was meaningful. [Elm and Robin](https://github.com/stevenrichter16/caves_of_ooo/blob/ed02d2beed0825ccc3e1d8b2411253d5d596a8d2/Docs/DesignLab/evidence/DL-046/README.md) · [Briar's raw search](https://github.com/stevenrichter16/caves_of_ooo/blob/ed02d2beed0825ccc3e1d8b2411253d5d596a8d2/Docs/DesignLab/evidence/DL-047/another-way-to-the-smith/PLAYER.txt)

When the same obstruction recurs, prefer a bounded improvement that helps more than one situation: recognizable roles or objects, useful local identification, grounded referrals, or an action available where the player reasonably tries it. More dialogue is one possible solution, not the default. Local knowledge may identify a service without revealing distant live stock or everyone's position. Keep discovery of the world while making familiar actions dependable.

After DL-048 reaches a safe disposition, favor one continuous outing with an ordinary earned character, unless actual play reveals a stronger priority. Let the traveler form or retain a purpose from visible play, prepare, act in the field, adapt or retreat, return, and use or reconsider what they gained. An existing tool, learned capability, survival need, crafting opportunity or environmental rule is a strong candidate when it changes the decisions. Rowan's preserved interest in forging is one available lead, not a mandatory campaign. Do not require a new mechanic, combat, destination, reward or complete replay for every small repair.

Judge the experience across that continuity. Observe where the player's effort goes: making informed plans, experimenting and recovering, or repeatedly identifying the right person and finding an available action. Record moments when an intention is lost, and what the player can do or wants to try afterward. Compare a sensible existing alternative. The next flagship should improve that experience, rather than merely complete another isolated interaction. Keep implementation choice and evidence-based pivots with the builder.

Danger remains a useful uncertainty, not an automatic balancing defect. Tanner accepted eight HP knowing the offering's price, then lost the trip to much larger attacks upstairs. A log saying an enemy lost sight did not make the next step safe. If play returns to that risk, distinguish understandable danger and useful preparation from misleading cues or an unreadable retreat. Do not reduce damage or guarantee survival solely to obtain a successful replay.

A coherent journal is not sufficient evidence of enjoyable pacing, balanced danger or sustained human motivation. Directed goals, staged saves and prompted follow-ups remain valuable when labeled. Keep at least one relevant stretch where the player's next purpose comes from play. Continue autonomously within the existing window; this guidance adds no hourly approval gate.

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
