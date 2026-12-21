# Caves of Ooo | Make the first ten hours extraordinary

## Assignment to the implementing agent

You are the gameplay designer, Unity/C# implementer and primary playtester of **Caves of Ooo** in [stevenrichter16/caves_of_ooo](https://github.com/stevenrichter16/caves_of_ooo). Work in the actual project. Start with a short baseline play session, then implement the five phases below in order. Take each through design, implementation, play, revision and verification. Continue automatically when a phase passes. Do not stop at an audit, a plan, a collection of prompts or an implementation awaiting somebody else's playtest.

**Every phase must leave a game I can launch and enjoy on its own. You must personally play the changed game and pass that phase's acceptance checks before starting the next.** A test suite, a teammate's report, an old video or a simulated transcript cannot satisfy this requirement. Finish the fifth phase with the same discipline.

### How to use this brief across sessions

Read the common rules and the five phase outcomes first. In each session, work from the first unpassed gate. Keep only the relevant source, current phase and short campaign index in your working context. Carry forward the last tested revision, unfinished experiment and actual evidence. Recheck changes made by others before resuming. Do not restart an accepted phase just because the conversation changed.

| Phase | What I should be able to do in the playable checkpoint |
|---|---|
| 1. Recompose the opening | Solve the cellar in my own way and change how I move through familiar ground |
| 2. Make people memorable | Gain someone's trust, use it elsewhere and experience a justified response to a breach |
| 3. Connect expeditions | Carry equipment, knowledge or a promise across regions and reconsider my original plan |
| 4. Make consequences visible | Return after time away and recognize which opportunities changed and why |
| 5. Play for stories | Pursue distinct lives through an integrated opening revised after sustained play |

### The experience I want

At first, a low wall makes me walk around. Half an hour later I know how to cross it. Eventually I realize I could change the walking route for someone else. Much later I have a key to a place people have spent years trying to enter, and I might choose to lock it again.

Build a game in which knowledge becomes power, familiarity becomes attachment, and using one ordinary object well can change several people's plans. Let a player surprise you. Give as much care to a quiet decision about two pieces of clay as to a dangerous descent.

Aim for a player who can tell a specific story about a choice, knows a person or place worth revisiting and has a plan of their own for the next session. Preserve equally viable lives as an adventurer, naturalist, merchant, craftsperson, wanderer or opportunist. These are ways to play, never new classes or prescribed routes.

### Pacing to test

| Approximate active play | Experience to aim for | One possible memory |
|---|---|---|
| First 10 minutes | Notice an actionable mystery and a practical problem | “Someone else has written on the well notice.” |
| 10–60 minutes | Choose a risk and gain a capability that changes a familiar space | “I came back the short way.” |
| Hours 1–2 | Meet someone whose judgment matters elsewhere | “The cook's word got me into the tied beds.” |
| Hours 2–3 | Catch a person doing real work and find a way to affect it | “There were still three rabbits.” |
| Hours 3–4 | Prepare, improvise, retreat or return to a dangerous place | “I kept the timber and found another entrance.” |
| Hours 4–6 | Let distant problems compete for the same cargo | “I went for fish money and came back wanting a working clinic.” |
| Hours 6–7 | Apply hard-won knowledge to someone else's danger | “I knew what that shadow meant.” |
| Hours 7–9 | See ordinary recordkeeping become deeply strange | “Someone had already filed a living person's last words.” |
| Hours 9–10 | Make a consequential decision and live with it | “I gave the key a second use.” |

These windows are design hypotheses. The five **development phases** each improve the playable experience across time. Never unlock content by elapsed playtime, hold a job open for the player, force an itinerary or stretch a short route until it fills ten hours. Some players will reach Stillleaf early. A fisher who never visits it can have an equally successful ten hours.

## Working agreement

1. **Establish the actual baseline.** The design was checked against `main` at `3251a66127867a6b73a1a1ffed494c15337fde77` on December 20, 2026. Inspect the current checkout, branch, upstream, pending work, project instructions, active ownership and `ProjectSettings/ProjectVersion.txt`. Fetch current references if available. Record what you actually use. Preserve unrelated work, saves, active Unity sessions, automation and builds. Follow the current authorized branch and publication workflow. This assignment adds no authorization to force-push, overwrite a live build or change someone else's session.
2. **Read for the task at hand.** Start with applicable repository guidance, `Docs/SYSTEMS-DESIGN-PRINCIPLES.md` and the relevant portions of the references at the end. Distinguish current instructions from historical campaign notes. Verify live code and data before relying on old addresses, quantities, test names or delivery claims. Resolve discrepancies in favor of actual playable behavior and current owner direction.
3. **Play before editing.** Start a normal new character. Observe the first screen, choose a direction, attempt a useful action, leave and return. Capture the first point where you need outside knowledge. For each subsequent phase, establish a short before comparison of the relevant experience. Keep a few legitimately earned private saves at useful forks.
4. **Preserve what already works.** For each proposed change, classify the existing behavior as working and readable, working but hard to find, disconnected, misleading or absent. Demonstrate strong existing interactions in play and preserve them. Spend implementation effort on the actual gap. A list of existing features cannot close a phase. Each phase must deliver a concrete improvement the player can experience or, in Phase 5, an evidence-based decision to retain a tested experience.
5. **Use the existing game.** Prefer placement, composition, short authored lines, relevant context actions, existing recipes, dialogue predicates, settlement concerns, testimony, journals, map knowledge, physical work, AI goals and persistent world state. Where a connection is missing, make the smallest reusable change through the existing Entity, Part, event and transaction model. Keep named story content in its normal content layer. Avoid scripted solutions keyed to coordinates, seeds, classes or elapsed hours.
6. **Keep adventure voluntary.** No compulsory tutorial, new reputation meter, omniscient guide, checklist overlay, manufactured hunger, escalating upkeep, universal quest arrows, artificial shortage or generic memory framework. Reuse approved art and the normal flat 16×24 presentation. Improve composition, silhouettes, contrast, sightlines and state readability within that style. Keep protected mysteries intact, including the Tenth Fire and its exact sparse examination.
7. **Respect physical consequences.** Preserve identity, custody, finite stock, permissions, ordinary action costs, movement, interruption, time, source ownership and saved worlds. Use the real quote for preview and commitment. Revalidate before spending. Reject stale actions without partial payment or duplicated effects. Inspecting, hovering or cancelling must preserve game time, RNG and resources unless a plainly disclosed existing action costs something. No unearned stock, duplicate rewards, reset corpses, instant offscreen knowledge or retroactive regeneration of a visited site.
8. **Work in small playable increments.** For each change write down the intended player decision, the present obstacle, the smallest intervention and what would disprove its value. Add a failing regression where appropriate. Implement, compile, test and play the change. Compare what happened to the prediction. If two implementations produce the same quality of play, keep the simpler one. Keep unrelated simulation expansion out of this campaign.

## Mandatory playtest and release rule for every phase

Use the following procedure in addition to each phase's specific checks.

1. **Run the candidate.** Use a private project or verification clone with separate preferences, saves and output. Confirm the selected Unity instance and exact source revision. Prefer a rendered standalone player. An isolated, rendered Unity Play Mode run through the real main scene and ordinary input is acceptable when it exercises the same behavior. Use the project-pinned Unity version, 6000.3.4f1 at the reference revision. Do not run a batch utility in the owner's open Editor.
2. **Play it yourself.** Start at least one fresh game on that candidate. Use the real build chooser, movement, examination, inventory, conversations, world map, interactions and save menus. Observe the screen at normal zoom and follow the information a player can actually see. Make decisions as you go. Drive the player directly or through a verified input bridge. A scripted input replay can check a known route but cannot supply the exploratory pass.
3. **Contrast choices.** Play a materially different route or a refusal. An isolated copy of an earned save is appropriate for matched comparisons. Include an interruption or failed assumption, a recovery or useful retreat, a changed-location revisit and a real Save → Quit → Continue. Test an earlier phase's core interaction on every later candidate. Vary builds and seeds across runs. Keep at least one previously unexplored seed for Phase 5.
4. **Separate evidence.** Record ordinary exploration, guided native play, controlled demonstrations and automated checks separately. Hidden telemetry can explain the outcome after the decision. Never use hidden paths, state edits, forced schedules, teleports, donated equipment, invulnerability or removed enemies as evidence that an ordinary player can accomplish something. Treat prior play reports as leads. Rare branches may use clearly labeled controlled tests in addition to ordinary play. If a required player journey is unreachable, improve the opportunity or document the blocker and stay in the phase.
5. **Check correctness and experience.** Exercise affected systems, adverse cases, prior regressions, persistence and deterministic generation. Inspect relevant views at the supported resolution and a smaller supported viewport. Compare action counts, time, costs, injuries, player knowledge and useful alternatives where they affect a decision. Investigate new errors, log floods, visible hitches, save growth or runaway processing. Reproduce alleged pre-existing failures on a matched baseline.
6. **Fix and replay.** If the only reason you knew what to do was that you wrote it, locate the missing clue. If a decision has a universally superior answer, repair the costs, circumstances or geometry. If something feels tedious, remove friction at its source. Retest the failed moment and the downstream consequence on the corrected build. Keep failed attempts and disclose limits.
7. **Close the gate.** Record a reproducible, launchable candidate, its exact source identity, evidence and verdict. No new blocking regression, broken save, misleading essential cue, unreachable required interaction or unplayed phase may pass. A phase under repair is still the current phase. Continue immediately after a verified pass.

If play is blocked, try the available isolated player, input, build and Unity recovery paths. Continue independent work within the current phase. If none can restore play, mark it **BLOCKED**, preserve the working state and give exact resume instructions. Never proceed to the next phase on the strength of code review or automated tests alone.

## Phase 1 — Recompose the opening

**What I can play**

A new character can notice a reason to explore, choose how much risk to take, gain a useful skill, use it on familiar ground and return with competing plans for a scarce resource. This must work before any new dialogue from Phase 2 is present.

### 1A. Design the first view and the first walk

Start with the ordinary Spread selection in `FreshGameStart`. Verify where new characters actually land. At the reference revision the glade near (11,10) is preferred when eligible. Sill lies west. A scenario override or alternate generated start needs truthful local guidance.

- Capture the first screen with the normal interface. At a glance the player should recognize themselves, walkable ground and one intriguing destination. In the first short walk, reveal a practical problem, evidence of somebody's work and a way to leave. Move existing props, clear clutter or adjust local silhouettes before adding instructions. Keep the cellar mouth distinguishable from crops and masonry by shape, including in poor light.
- Stage the actual damaged lined well, the finite reed basin, cultivation, the low crossing and the old store so the player understands why somebody once worked here. Show dry soil only where it is dry. Keep the well in the glade distinct from Sill's bitter village well and its different repair.
- Split the notice into a readable first impression and optional detail. Keep the delivery short. Where the local facts support it, try wording along these lines.

> Fire clay below the west ruin. Two measures for the well. Scratching in the broad passage again.
>
> A second hand has squeezed in a line.
>
> Orven could use two for the pan. He'll feed you either way.

The second voice introduces a person and a competing use. Let closer inspection reveal the service passage, manual and bearings. A historical notice describes earlier stock. Live claims require actual observations. Retain optional journal lessons and the ability to head elsewhere immediately.

### 1B. Make the cellar a decision before it becomes a fight

Let players acquire enough evidence of danger to hesitate before the first irreversible commitment. Test how the entrance reads from both approaches. Use the real Scrabbler, scuffed passage, cover, beam, service route and clear return landing. Never reveal an unseen guard's current location through a wall. Verify that retreat is possible without opening the cache.

Exercise each available start in focused play. These are hypotheses to test against live kits.

| Start | Opportunity to preserve | Failure to investigate |
|---|---|---|
| Duelist | Invite a risky attack and exploit a miss | The only sensible move is repeated basic attacks |
| Breaker | Use strength, positioning or a movable obstruction | Hauling has no usable standing square or costs more than the benefit |
| Stormcaller | Pass under Calm or exploit real wetness and positioning | The UI implies that peace survives damage or allows safe rest |
| Bombardier | Trade a finite flask for a safer approach | The target, splash or self-risk is unreadable before commitment |
| Warden | Use a defensible approach and decide when to advance | The entrance offers no meaningful position to hold |
| Hurler | Choose a line, throw a real weapon and plan retrieval | The landing or pickup cannot be understood |
| Classic | Try elemental interaction or take the service route | Basic navigation silently assumes a specialist ability |

Keep the service detour open to all. Allow fights, avoidance, failure and returning with help. Treat actual skill ownership, strength, target state, ability costs and enemy actions as authoritative. Support new or renamed builds using capabilities. Resolve obvious opening injury or unavoidable-death regressions locally without granting plot immunity.

### 1C. Give the reward a use on the way home

Preserve the finite cellar packet, including two fire clay, Ditchkeepers' Footwork and the appropriate extra reward on eligible worlds. Keep Read, Equip, Sell and Leave as real decisions where supported. Show how to use a newly learned skill even if the hotbar is full.

Compose a view of the worn crossing with clear footing on both sides. Leave the walk-around. Verify the distinction between a two-cell jump to open ground and landing short to strike a selected creature. Preview the actual landing, handle an occupied or undisclosed tile safely and preserve the archive barrier. Give the player a more consequential second opportunity at the dispatch yard.

Let freight give the wall another meaning. When a relevant order can be quoted, make the actual detour, free loose carry and paid carriage understandable. Let the player compare the same load before and after a physical opening. A porter walks through a gap only when it is on their chosen traversable route. Preserve interruptions, spills, earnings and refunds. The old eight-to-seven-dram comparison required 35 dagger strikes. That is evidence of a working rule and questionable value. Test appropriate tools and repeated use before presenting demolition as a worthwhile investment. Never promise a saving.

### 1D. Let the player test their judgment at the Trappers' Dispatch Yard

At the southern yard when generated, compose the shallow lichen, trap teeth, service beam, clear approaches and partial view of the enclosure into one legible situation. Show only visible loot. Let players withdraw with a useful shallow find. Preserve the deeper reward, normal hostiles and how opening a passage can release occupants.

Check jamming a still-armed spike trap with real timber, moving or cutting the beam where supported, breaking an ordinary wall, using Vault for position and trying to pull a pursuer onto the trap. Test what happens if an NPC has already sprung it. Preserve ordinary pathfinding and targeting. If baiting fails, diagnose whether the creature sensibly avoided danger, the idea was poorly communicated or a shared rule broke. Never script an enemy to step on a trap. Give a player who turns back a useful reason to return.

### Phase 1 playtest and exit

- Walk from New Game to the cellar and back on two fresh seeds with different approaches. Use the manual in one run. In the other, bypass the guard, leave the manual or explore elsewhere before returning to tackle the cellar. Play a short opening decision on every available build. Record what the screen communicated before acting.
- On an eligible world compare the crossing on foot and with Vault. Inspect a real freight route before and after opening the wall. Test one unavailable landing and one obstructed shipment. Verify what persisted after Continue.
- Visit an admitted yard through ordinary travel. Recover and use or sell something from the deep cache in one run. Play a withdrawal or shallow harvest in another. Check loss of the trap opportunity and an unplaced-site fallback separately.
- Spend the first clay at one working destination, then revisit the competing need. Confirm both are distinguishable before payment and that ordinary food, water alternatives and onward travel remain possible.

**Pass when** the first outing already tells a complete story, at least two approaches made different costs or risks matter, the reward changed a later action and a player ignoring the suggested route can still have a productive outing. Document any instruction that required reading source code and remove that dependency before advancing.

## Phase 2 — Make existing people memorable

**What I can play**

Help a particular person, discover another person who cares, break or honor a local expectation and come back to a practical difference. A player who never accepts a formal quest must still meet people worth remembering.

### 2A. Write people who have work to do

Give the following ten roles attention. Keep their actual identities across travel and Continue. Bind generated names and jobs to the current world. Do not collapse two people with the same name or turn a job replacement into the previous worker. For each, deliver a recognizable first encounter, two contrasting responses to real situations and at least one useful action or concrete lead. Use the best existing lines where they already achieve this.

| Person | What they notice | What can change |
|---|---|---|
| Orven Kett, wayside cook | A usable pan, ingredients owed, an overdue porter | Introduce a repairer, prepare a parcel, investigate a credible sighting |
| Nella Tern, seed keeper | Viable seed, the difference between open and tied beds | Admit a visitor, suspend access after a witnessed breach, accept restitution |
| Sella at the dressing shelter | A wounded traveler and a broken or braced bench | Explain immediate portable treatment or prepare a dressing |
| Tine's innkeeper | Whether the weir supplies the kitchen and what is already on the shelf | Offer the live price, explain the change, retain unsold meals |
| Tine's retired scribe | The gap in her memory and who supplied the missing account | Preserve the gap in her own hand or add the reported reading |
| Sill's provisioner | An actual order, reserve or current shortage | Explain the open bid, direct the traveler toward work, acknowledge a delivery |
| A working porter | The particular box, destination, fare, delayed passage or injury | Walk a different path, take help if eligible, complete or lose the job |
| A local craftsperson, preferably a smith with a live material need | Which tool or reagent they can use today | Quote a specific input, explain a refusal or complete a useful commission |
| Hollin Vesk | Three shelf numbers and a place her institution cannot freely search | Trust an outsider, receive a register or record an honest account of refusal |
| Teodra Halm | Exact last words, custody and promises | Void irregular cards, open a real file or hold someone to their word |

Use short, purposeful exchanges. Have someone point to work they would visibly be doing anyway. Keep trade, refusal and departure easily accessible. When a recurring line changes, let its content earn the player's attention. Avoid repeating congratulations on every bump.

### 2B. Make an introduction worth more than a generic reward

Build the most satisfying local chain around Orven and Nella. Both the well and batch pan should be attractive uses of the initial clay. Keep the public oven and cot useful with the pan broken. Show why one wrapped meal might be worth making. It compresses healing and treatment for ordinary bleeding into one action at the cost of ingredients, time, money and some total healing. Verify the live recipe, bill and effect before writing descriptions.

Play the following sequence through actual actions.

1. Spend the clay on the pan. Let Orven acknowledge eligible work when he can establish who did it. Give the player a brief, memorable recommendation. A possible line is “If you're going north, tell Nella I trust your hands.”
2. At the garden, make the physical distinction between public beds and the two tied beds clear before harvest. Let the player choose to relay the recommendation. Nella learns of it at that moment. Keep paid access, refusal, public harvesting and the possibility of an illicit harvest.
3. Use the real maturity and moisture of the plants. If marlroot is dry, let the player discover how to water it and do something else during growth. If pitchpod is ready instead, show a credible use for it. Preserve seed yield, replanting and the finite tray.
4. Prepare actual marlroot clods into fire clay and restore the well. Let returning to the glade reveal the result in normal use. Also try repairing the well first, paying for access or obtaining clay elsewhere. Do not make the recommendation the uniquely correct choice.

### 2C. Give knowledge boundaries

For every new line or reaction identify the individual, the relevant object, how the individual learned the fact and what could make it stale. Prefer simple queries over the authoritative state. Add a small persistent fact through existing mechanisms only when a difference matters later and cannot be reconstructed.

- A current observation supports “That bed's been replanted.” Crediting the player requires witnessed work or a credible report. Rain can water a bed. Another person can move an object.
- A firsthand report supports “You saw her at the crossing.” It cannot certify that she is still there. A report about one porter cannot resolve another porter's job.
- A local witness can object to an actual unauthorized harvest. A hidden act, an examination or a cancelled interaction must not create a witness. Test dropping, retrieving and returning items without erasing ownership or manufacturing guilt.
- A settlement rumor conveys the event it actually carries. It cannot identify a player, current stock or a secret motive without evidence. Keep silence available where someone knows nothing.

Use the existing Wayside search as the quality bar. If Orven accepts a credible sighting during his search, his route can change. The box remains with its carrier until the actual transfer. Protect his finite effort, stale leads, subsequent sightings and interrupted searches. Reuse the underlying verbs wherever warranted. Do not make every named person issue a tracking quest.

### 2D. Let someone notice the wrongness of a record

Start the mystery quietly. Preserve the elder's reaction to the sound in the water at Sill. Give it room between routine log messages. Use existing triggers for The Bridge Money, including its prerequisite. In Marrowstye, let the player meet someone affected by premature records if a real person can be bound to a specific case. Write a compact reaction before and after a ruling. For example, “They came to confirm my last words this morning. I told them I hadn't decided yet.”

If the source defines only anonymous records, keep attribution with the filer or author an explicit in-world association using existing content and persistence. Never pick a random nearby person and assert a connection. Keep the identities of the living, absent and dead coherent. Preserve the difference between local investigation and a central ruling.

### Phase 2 playtest and exit

- Play the full introduction and replacement-clay journey. On a matched branch repair the well first. Meet Nella before Orven in at least one run. Test a valid introduction after Continue, an unsent introduction and a paid route without it.
- Take something with permission. Separately attempt a witnessed breach, leave, return and settle it with real goods. Contrast an unseen act or a cancelled action. Inspect a depleted or immature reserve and verify that permission alone never supplies a crop.
- Meet the ten selected people in actual play across sessions. Capture what distinguishes each and sample conflicting states. Trigger at least one genuine behavioral response beyond dialogue. Exercise absence, changed ownership, job interruption and repeated conversation in focused checks.
- Enter Sill during normal play and check that the elder’s first reaction can be noticed amid routine log traffic. Visit Marrowstye, follow a premature-record case through a local investigation or a ruling and verify who actually knows the result on return. Confirm that a refusal leaves no invented resolution.
- Revisit a named person after an unrelated outing. Check that their new behavior is understandable even if the player skipped the relevant conversation. Repeat Phase 1's key journey without relying on any new dialogue.

**Pass when** a player can get a practical benefit through a personal connection, lose or decline it without stalling, and explain how someone could know what they said. Record one moment where a person changed the player's next plan. Fix any false credit, unexplained refusal or infinite reward before advancing.

## Phase 3 — Connect expeditions

**What I can play**

The player can leave with one intention, discover a competing use for what they carry, change course and come home with a new reason to travel. Connect all six journeys below. Keep each optional, useful halfway through and accessible from more than one lead.

Before implementing a link, trace both ends on the same current build. Record how a player could learn it, the exact object accepted, required tools and access, what the action spends, what becomes unavailable and the next useful destination. If the only connection is in a design document, put a truthful lead or consequence in the game. Prefer a single clue at the moment of use over an inventory of future possibilities.

### Journey A — Spend the clay twice by earning more

Make the Phase 2 chain work as an excursion in either direction. At the well give a reason to want reliable filling when the small basin is depleted. At the kitchen show the difference between cooking immediately and ordering portable provisions. At Nella's reserve let the plant suggest its material use before its destruction. Let the player carry a useful seed home.

Test a player who first spends the clay on a different legitimate project. Test a player who comes back to a dry bed. Allow alternatives such as waiting through other activities, watering, acquiring ingredients elsewhere or giving up. Demonstrate the wrapped meal on an injured character when its action economy matters and compare the separate ingredients. A meal eaten at full health is weak evidence for its usefulness.

### Journey B — A cold harvest, a weapon and a buyer

Use an actual frost lichen source such as an admitted yard or northern works. A smith, reagent description and equipment preview can establish different uses at different times. Ensure a player can discover the tradeoff between selling the lichen, preparing a freezing coating, using supported cold terrain interactions and saving it for a fish. Respect seasonal availability and current recipes.

- In Tine, let a novice learn to net fish from rings beside the duckboards. Preserve net rental and return terms, weaving from two knotflax cords, fish traps, quiet travel and choosing to do something else. Make the difference between currency, refundable rental value and sale proceeds clear. A successful cast draws from the same basin stock as traps. Deep shoals and depleted water have distinct recovery rules.
- Let the player discover that different basins yield different species. Verify a cutlass source in the Stump. Never imply that the nearest lake guarantees one. Let a player read actual catch information before committing to a lengthy return trip. A plain lake perch still has value.
- Catch a real cutlass perch, freeze it with an eligible reagent, equip it, fight or otherwise exercise it as a weapon, then thaw it at a supported fire while held. Choose whether to cook, eat or sell it. Verify one fish throughout. No one should be holding a blade after selling its thawed fish. A frozen blade or cooked dinner must not receive the fresh-fish premium.
- Let the player argue with themselves about timing. Sell the fresh catch while the weir is gapped, or help close the gap first. The player who chooses food, a weapon or an improved settlement over cash has made a valid choice. Give two suitable fish and pale-salt their existing alternative as a portable meal.

### Journey C — Four timbers, two cords and a crossing

Make Tine, the dressing shelter, Cutbank Crossing and the Peat Works legible as a local expedition. Reference addresses run east from Tine (13,7) to the shelter (15,7), crossing (16,7) and works (17,7). Preserve the world map and alternate entrances. Give a good reason to walk through the district even if another route can skip it.

Play Cutbank from the same fork in both directions. An old comparison measured 58 steps along each dry detour. Recheck the current geometry first. When the north boards are staffed, make four drams buy a perceptible advantage such as a materially shorter crossing. If the price buys little, shorten the actual path using existing boardwalk pieces and validate the new geometry. Give the southern bank a credible attraction through its free passage, accessible gathering, cover or approach. Keep the direct mire route temptingly quick and dangerous. Verify whether each claim is true in real turns. A painted lane alone has no effect.

Show a player what they can infer about acidic mire, the banded frog, poisonous gas if mire is heated, and raised dry ground before they commit. Armor is distinct from immunity. Preserve pursuit, rain, hostility, ordinary access rules, legal edge travel and a retreat route. Test the crossing with different builds, health and loads. Do not invent a hostile encounter to justify a toll.

At the abandoned works, distinguish the finite salvage frame from the other work rig. Let the player discover the locker, including two cords and weapon components. Use the following reference bills as hypotheses to verify against current costs, tool requirements, project progress and duration.

| Decision | Reference cost | Why it matters |
|---|---|---|
| Strip the old frame | One finite opportunity | Four salvaged timber leave the site |
| Patch the weir personally | One timber | One day of supply, then check for a renewed gap |
| Sell the town its whole project | Four lengths in total, less any already delivered | Paid work and a two-day repair once completed |
| Rebuild by hand | Two timber, two accepted stakes and a carried hatchet | Durable local supply with no contract tax |
| Hire the Concord | 45 drams and one day | Durable supply with the catch tax |
| Brace Sella's bench | Two timber or one timber plus one eligible rough field haft | Opens treatment preparation if a worker is available |
| Make a dressing | One sumpsieve pad, one cord and two drams | Treats ordinary poison and bleeding together. Verify gas-specific limits |
| Weave a net | Two cords | Keeps a fishing livelihood available |
| Jam live spikes | One timber | Preserves a safe way through that entrance |

Make opportunity costs visible at the decision, including when a substitute consumes a weapon component someone meant to keep. Preserve water and tools, remaining materials and independent use of a loose pad or bandage. Do not show an omniscient shopping comparison. Let the player consult already learned information.

Compare a player who wants cash, a wounded traveler who needs treatment, and a prepared craftsperson who brings stakes and a hatchet. A well-prepared player may solve both permanent repairs with the four recovered lengths. Reward that insight. Do not force scarcity by taking away an earned solution. Verify what actually changed on the far side after the return trip.

### Journey D — Follow the light from Sill to Quillhold

In a staffed world, make the real walk to the reedfrog pen, gate use, collection, return, press and sale readable from a normal visitor's path. A curious player should be able to follow a worker and ask the provisioner about stock. Use the existing time-of-day language. Never bill a missed harvest as work completed. Ordinary opening stock, reserved freight and newly produced oil have different origins. A shop selling oil does not establish that a particular bottle came from the worker just observed.

Give the player a lead to the dark copy-desks as a plausible use for oil. Preserve three measures of supported lamp oil or settled oil, including valid mixed payments and remaining vessel contents. Preserve the alternative of reading the condition report. Let a player who helps light the desks actually light a torch from a working desk and check the next consignment. Try the same action at a dark desk.

At Tine let the old scribe's gap point toward Quillhold or a writing-ink source such as Marrowstye. The three writing-ink portions for her copy, the lamp oil at the desks and the player's Ink reward are distinct. Keep blots, sealed vials, quantities and currency straight. Give the two versions of her copy different local responses. Lead naturally to Hollin through her work. A traveler may meet her without helping a single copyist.

### Journey E — Learn shelter for yourself, use it for somebody else

Provide a learnable, ordinary route to a functional shade awning. Identify the current source and cost in the world. If a legitimate acquisition path is missing, connect an existing recipe, stock source or service using normal scarcity and permissions. Show the shade footprint, condition and limits using existing readers. Do not hand out a scripted rescue kit.

In a hunted basin, let environmental signs and observed shadows teach the Sky-Sari's attack. Give the player a chance to choose a quieter alternative. On return, account for creatures that have moved toward the water. Try leaving the marked cell, abandoning the trap, sheltering a position and working under actual cover. The risk from ordinary ground attacks remains. Keep the option to return with better preparation.

Then test the same knowledge on another traveler. Can a porter under a real shadow reach a safe adjacent covered cell? Can a wounded eligible worker accept food and resume a journey with the original cargo? Try a blocked refuge, a stay order and a late response. Protect voluntary retreat. A player must be able to help without first accepting a rescue quest. Keep the bird's ecology intact.

Historical shelter and feeding captures used controlled conditions. Seek genuine opportunities in generated worlds. If a job and predator can never overlap, find a plausible existing route or terrain adjustment, or document the remaining limit. Check the rare interaction under controlled conditions as well. Do not spawn a bird on cue, injure an NPC for dramatic effect or report two unrelated tests as one natural rescue.

### Journey F — Decide whose words survive

Weave an optional thread through Orven's introduction, Sill's nonexistent bridge, Gantry's records, Tine's unfinished account, Marrowstye's premature cards, the Salt-Vault and Stillleaf. Use independent points of entry. The player can ignore the theme and still resolve each local problem.

- Preserve the choices to carry the elder's letter, inspect the tithe roll or pay for a quiet season. Preserve the difference between correcting the record and refusing its authority.
- Give the scribe's choice room to breathe. Supplying writing ink leaves her own account with an acknowledged gap. Bringing the collated reading changes what she can enter. Keep the reading and supply outcomes distinct.
- In Marrowstye, preserve investigating the disused wing, carrying sealed cards to the Indexer for a ruling and refusing involvement. A player who has seen Teodra void those cards may reasonably trust or distrust her later. Never announce the intended interpretation.
- At Quillhold let Hollin explain why an outsider can help. Use the keeper's last words to find the file at the Salt-Vault. Preserve the visible terms, physical key and consequences of any agreement, refusal, bargain or breach supported by current code.
- Make the Stillleaf descent viable with ordinary earned preparations. The player can bring tools, light, provisions and knowledge acquired on unrelated journeys. Ensure an informed player can find the entrance, survive or retreat, recognize the seal and examine the register and attached slate. Do not solve protected mysteries or make a key substitute for the decision.
- Preserve all three deliberate resolutions. Deliver the register to Hollin, file it unread with Teodra, or leave it inside and reseal the door from outside with the key. The last option should be discoverable at the physical door without spoiling it in the initial quest. Preserve honest reports, broken promises, loss and destruction. Never conjure a replacement original.

### Phase 3 playtest and exit

Play all six connections on the candidate across as many ordinary journeys as needed. Maintain one ongoing character through at least three linked journeys to catch cumulative costs and fatigue. For each, demonstrate an earned starting opportunity, a decision under uncertainty, a practical payoff in another context and a viable alternative. Do not use an isolated setup to skip acquiring the centerpiece.

Replay Cutbank's three routes from the same earned fork. Compare actual cost and danger outward and homeward. Play the tradeoff between the clinic and the weir. Keep an earned save with a frozen cutlass and a gapped weir. Thaw and cook it on one branch. On another, thaw and sell it fresh to the inn. On a third, close the gap before quoting the same fresh fish. Hold the buyer, lot, character and other price influences constant where possible. Verify whether the premium applies and explain any purse limits or rounding. Demonstrate a working desk as a fire source and ordinary shelter under real threat. Exercise the rescue behavior separately if no natural rescue opportunity occurs, and label the limitation.

Reach Stillleaf without F12 protection or supplied items. Preserve a private earned save before the decision. Play **all three** outcomes through ordinary input on copies. Attempt to reseal while carrying the register, then correct the mistake. Check the actual object, lock, promises, standing and reports after Continue. Develop the player-facing aftermath further in Phase 4.

**Pass when** the connections can be followed through play, a meaningful cost travels between locations, at least one deliberate bypass remains rewarding, and every key encounter has an honest exit. A chain that functions only with a hidden coordinate, a developer-only item or a forced rescue needs another iteration. A rare natural rescue can remain unobserved if ordinary play established both the danger and the shelter action, the overlapping conditions are genuinely possible, and a separate controlled demonstration verifies the rescue itself. State this limit.

## Phase 4 — Make consequences visible

**What I can play**

A player returning after an unrelated expedition can recognize what happened, distinguish what lasted from what expired and make a different decision. Give the world the first chance to show the consequence.

### 4A. Keep the evidence where it belongs

For each important decision, identify the authoritative state, a visible local difference, a practical consequence and who could plausibly talk about it. Use a changed object, motion, price, stock, route, availability or an existing character response. Choose the smallest combination that communicates what matters. Add detail in Examine when the immediate change needs explanation. Use the existing journal for personal commitments and learned facts.

A shelf can show a remaining meal. It cannot prove the weir is still sound. A visible rack can show a strip of meat. It cannot identify the person who supplied it without evidence. An old journal entry should remain true when the world changes. Give current local evidence priority over stale directions at the point of action.

### 4B. Give Sill a quiet story about a rabbit

Implement this as a discoverable interaction with the existing business, without a rescue marker or morality reward.

1. In a fresh, staffed town make it possible to see a breeding pair and the eligible extra rabbit, the gate, the curer and the work rack on an ordinary walk. Keep occlusion honest. Do not force a particular count or shift.
2. When an actual funded request is open, the shop lacks the relevant uncommitted food, and intervention is still possible, give the player a concise clue. A possible line is “One strip of dried meat before the curer gets there and we can leave the third rabbit till tomorrow.” Use the live reward and local time. Do not promise a saved animal after the harvest has happened.
3. Distinguish accepting the request from delivering an eligible portion. Check whether the two actions are realistically available in time to a player standing at the counter. If the only useful window is too brief, let the player anticipate the need from the worker's ordinary schedule or current stocks. Keep the shop funded and reject stale requests. Do not freeze the curer or reset the day.
4. After a timely delivery, let the physical outcome speak. The extra animal can remain. No invented meat appears on the rack. Without intervention, a successful harvest can leave the breeding pair, a real portion in transit, drying work and a later kit. If the player arrives late, the game should acknowledge only what still applies.
5. Watch an interrupted or unstaffed case. A curer stalled by danger, a broken rack, a missing breeder or no downstream business is different from the player saving an animal. A later successful order is possible. Avoid sentimental promises of permanent safety.

### 4C. Make revisits worth the walk

Check every row on the current candidate. Add a cue only where the experience fails without it. Preserve current mechanics that already communicate their state well.

| Place | What the player should be able to observe or use | Misleading case to disprove |
|---|---|---|
| Glade | Draw water after repair, use the new gap or inspect the actual route | A cleared wall promises a saving even with another blockage |
| Yard | A jammed or spent trap, moved beam, emptied cache or recoverable item | Loading the zone restores the original puzzle |
| Garden and kitchen | Soil state, tied beds, remaining seeds, a pan in use, a prepared parcel | Natural growth gets credited to the player or collection pays twice |
| Sill | A real worker, gate, rack, shipment or shop request reaches a different state | A reserved portion is offered again or a worker acts while absent |
| Tine | A repair, a newly supported consignment, ordinary prices, a renewed gap or a catch tax | A stale price persists or yesterday's unsold roast disappears on expiry |
| Shelter and Cutbank | A working bench, actual supplies, new treatment options and a familiar route | A broken or unstaffed station promises instant treatment |
| Quillhold | A usable lamp and the appropriate change to future stock | A dark desk lights the torch, or an old lot silently rerolls |
| Roads | A reported sighting alters a search, delivery completes or goods remain at a spill | A report or injury automatically counts as delivery |
| Marrowstye and Stillleaf | The actual ruling, location of the record, seal, reaction and unresolved promises | Both factions claim possession or the player is penalized for a promise never made |

Use the existing regional news rules where appropriate. For example, a hand repair of Tine's weir can be heard about in Sill or Sumphold. A local fisher may care about prices while the elder cares about tomorrow's catch. Keep the two voices distinct. Do not reveal unreached discoveries, protected information or the name of an unseen actor.

### 4D. Control repetition and timing

Prefer one timely local response over overlapping banners, repeated barks and journal entries. Keep warnings visible through ordinary log traffic. Check darkness, fog, elevated paths, occupied cells and crowded interaction menus. Preserve the distinction between a remembered map tile and a currently observed change. A first arrival after a long absence should still be intelligible.

### Phase 4 playtest and exit

- Compare the same earned Sill situation with and without a timely dried-meat delivery. Record the worker, pen, rabbit count, food, payment and what a bystander can actually see. Test acceptance without delivery, late delivery and absent business. Preserve real-time opportunity in the ordinary run. If the only successful intervention required pausing or positioning through a developer tool, fix discoverability and repeat.
- Revisit at least four changed places after doing other work. Include one temporary effect expiring, one enduring investment, an interruption and a site the player intentionally left alone. Test the complete matrix with targeted checks. Verify current stock separately from future supply.
- Quit while a process is pending. Continue, leave, return and observe settlement. Compare against a matched uninterrupted branch. Exercise two different rumor sources without granting omniscience.
- Return to both interested parties after a Stillleaf decision. Check what happens when someone never made a promise, broke one or has already reported the outcome. Verify the other resolutions on earned branches whenever the affected behavior changed.

**Pass when** an observer can infer at least one consequence from the environment alone, another from someone's behavior and another from a changed opportunity. Record the evidence before looking at debug state. Correct false or repeated feedback and replay the relevant return.

## Phase 5 — Play for stories, revise and prove the whole experience

**What I can play**

A coherent first ten hours that can hold multiple intentions. Let the largest uninterrupted stretch of play in this phase tell you what to change. Act on weak moments and prove the revision.

### 5A. Follow one character over time

Start a new character on the integrated candidate with a previously unused seed. Use normal difficulty and an ordinary build. Before moving, put away route instructions. Give yourself just this invitation.

> Go find something interesting to do.

Play ten hours of actual active exploration along one continuing character history. Use multiple sessions and ordinary Continue as needed. Record approximate active session start, stop and cumulative time. Count navigating, reading, considering choices, fighting, trading and recovering. Exclude tool latency, compilation, unattended input, idle waiting, debugging and writing reports. Track in-world time separately. Ten hours of world-clock advancement, an accelerated replay or ten disconnected one-hour samples cannot stand in for this run.

Keep meaningful failures, detours, waste and changed intentions. Use ordinary death and recovery rules. If ordinary rules force permanent loss, preserve that history and begin a fresh one. For this exception only, ten cumulative active hours across successive lives qualify if the player follows each life to its natural end or the ten-hour mark. Keep the global observation times and label the age of each life separately. Never count optional restarts, parallel forks or short comparison runs in that total. Report the longest continuous history and which late-game questions remain untested. If the session must end, save the character and resume this phase later. Do not pad a short experience with meaningless actions. Running out of worthwhile intentions is a finding to investigate, fix and replay.

Because you implemented the game, describe your own play as informed. Choose destinations from visible evidence, and mark every time prior project knowledge influenced you. Keep the guided regression routes out of this run. If an independent fresh-context tester is available within the authorized workspace, give them only the launch controls and the one-sentence invitation. Let them stop or wander. Observe before prompting. Keep agent, human and scripted evidence distinct. Never claim human enjoyment or recruit outside participants without authorization.

### 5B. Capture the player's actual intentions

Near 30 minutes, 2 hours, 5 hours and 10 hours, pause at a natural break. Before reading the journal or earlier notes, write a few sentences from memory.

1. What am I trying to do next, and why did I choose it?
2. Whose name or job do I remember? What did they do that mattered?
3. What did I learn that changed how I approached a different problem?
4. Where do I want to return, and what do I expect to find there?
5. What confused me, felt like administration or made me consider stopping?
6. What would I do differently on another character?

Capture the unprompted answer first. Empty answers are useful evidence. Afterward compare predictions to the world. Distinguish a deliberate mystery from missing information that made an ordinary action needlessly obscure. Note when prior knowledge, a coordinate or a menu label did the work that the world should have done.

### 5C. Try to disprove your favorite route

Use shorter fresh runs and earned forks to explore contrasting motivations. Cover all six styles across the campaign. Play at least two materially different fresh starts on the integrated candidate in addition to the long run. Use these as private test questions, never as mandatory character objectives.

| Motivation | Question to put under pressure |
|---|---|
| Adventurer | Can I discover a danger, withdraw, prepare differently and return to win through better judgment? |
| Naturalist | Can observation, cultivation, weather or an ordinary tool produce an interesting discovery without a quest? |
| Merchant | Can I weigh profit, travel, opportunity cost and my interest in keeping a place functional? |
| Craftsperson | Can a component or repaired station change the next trip, even if I ignore the intended buyer? |
| Wanderer | Can curiosity about a person, a sound, a job or a record sustain the next direction? |
| Opportunist | Can I break a local expectation, face only justified consequences and recover or choose another path? |

Keep at least one route free of Stillleaf and one free of the opening repair chain. Try an unfamiliar build, an inconvenient generated site, a merchant without the desired stock and a refusal that closes a real opportunity. Find out whether refusing leaves something else worth doing.

### 5D. Revise the game, then replay it

Review moments of curiosity, voluntary return, confused repetition, unplanned changes of direction and consequences the player noticed without prompting. Identify the biggest problems first.

- If players walk past the cellar, compare approach, contrast and sightlines before adding text.
- If every player instantly repairs the pan, find out whether reliable water had a practical use or its value was simply invisible. Keep resting and drinking comfortable.
- If a traveler only sees the rabbit choice in a test harness, check the request window, visibility of the pen and whether the provisioner gave sufficient warning.
- If most trips end when a marker disappears, give an existing person, material or unfinished question a credible reason to pull the player onward.
- If a life outside combat becomes repeated low-value trips, compare net earnings, risk, consumables, progression and nearby purchases. Improve the practical return using the current economy. Preserve different advantages among livelihoods.
- If a strange encounter becomes a checklist, remove premature explanations. Protect uncertainty about history while keeping immediate actions and their known costs clear.

For every material weakness, make the smallest useful change, replay from before the decision and compare the experience. Test the route most likely to have been harmed. If the change fails, revise or remove it. Run a fresh opening and a later consequence on the final candidate. If a revision invalidates an earlier phase, reopen that gate, correct it and rerun affected later checks before release. Be precise about how much play occurred on each revision.

### Phase 5 playtest and exit

**Pass when** the ten active hours, contrasting play, earlier regression checks and a final rendered replay after the last material change are complete. Show actual examples of these outcomes across the evidence.

- A self-chosen goal changed because of something the player observed.
- A discovery found a second use away from its original location.
- A person or place became worth a voluntary return.
- Two actual runs produced different, defensible choices in the same situation. Record the player-visible reason for each.
- An unsuccessful attempt led to a recovery, an interesting loss or a new plan.
- A meaningful story arose without a bespoke trigger, and an alternative life remained interesting away from the archive.

Judge each example by the witnessed chain of cause and effect. Separate demonstrated functionality, your design judgment and what still needs independent human play. If an intended result lacks evidence, say so and investigate. Do not write fictional player quotes or force the preferred outcome.

## Checkpoints, evidence and final handoff

Maintain one short, durable campaign index in the project's normal verification area. A suggested location is `Docs/Verification/FirstTenHours/README.md`. Link small phase records, representative captures and reproducible commands. Keep large binaries, private saves, logs containing personal paths and raw test data in the appropriate private verification location unless project policy calls for an approved artifact destination.

Use this record after each phase and whenever interrupted.

| Field | Required content |
|---|---|
| State | Phase, current increment, PASS / REWORK / BLOCKED, last verified build and source identity |
| Playable result | What I can try now, ordinary starting point, minimal controls, visible lead and an alternate direction |
| Evidence | Build and launch steps, seed, character, input method, active time, save provenance, before/after captures, route and actual result |
| Decision | What was known before committing, competing use declined, real cost, consequence and what persisted |
| Difficult case | Failure, refusal, interruption or missing opportunity, how it was handled and what remained playable |
| Quality | Tests, named regressions, prior-phase checks, failed attempts, correction and replay result |
| Resume | What remains, precise next action, private save reference and last trustworthy checkpoint |

Keep a compact table of the six journeys. Mark each step as observed in ordinary exploration, guided play, controlled demonstration, automated check or unverified. A single route may contain several evidence types. Preserve that distinction. Do not count repeated suites as independent cases or use old screenshots as proof of a new build.

At every pass, leave an independently launchable build or a reproducible playable source checkpoint with exact launch instructions and isolated save guidance. Give me a short progress update containing the player-visible improvement, one actual story or surprise, the main problem you found and the result of replaying it. Then proceed without waiting for routine approval.

In the final report, lead with **what I should play first**. Give me a spoiler-light opening suggestion and two very different alternatives. Put the solution details and Stillleaf outcomes in a clearly separated developer section. Include exact verified revisions, build and evidence locations, what changed in each phase, what you deliberately left alone, outstanding limitations and the most valuable next human playtest. State explicitly whether all five gates passed and whether the full active ten-hour run was completed.

## Repository starting points

Paths are relative to the project root at the reference revision. Read them when relevant. Follow moved symbols and current tests if the project has changed.

| Area | Useful starting points |
|---|---|
| Play and verification | `Tools/CloneVerification/README.md`, `Docs/MCP_PlayMode_Testing_Strategy.md`, `Docs/GRAPHICS-G3-FRESH-OPENING-ACCEPTANCE.md`, `Assets/Editor/Scenarios/SpreadDiscoveryNativeBatch.cs` |
| First hour | `Docs/SPREAD-OPENING-DECISION-DESIGN.md`, `Docs/TRAPPERS-DISPATCH-YARD.md`, `Assets/Scripts/Gameplay/Bootstrap/FreshGameStart.cs`, `Assets/Resources/Content/Data/Builds/StartingBuilds.json` |
| World placement | Under `Assets/Scripts/Gameplay/World/` inspect `GleanersDistrict.cs` and `Generation/Builders/` for `GleanersCellarBuilder`, `SpreadExplorationResidents`, `SpreadExplorationWorksites` and `SoddenDistrictBuilder` |
| Local relationships | `Docs/SPREAD-CONNECTED-EXPLORATION-DESIGN.md`, `Docs/Verification/MachineSystems/WaysideLivingPlayerWitness20261126/README.md`, `Docs/Verification/MachineSystems/PorterCrossing20261125/README.md` |
| Places and records | `Assets/Resources/Content/Data/Concerns/`, `Assets/Resources/Content/Data/PlaceConditions.json`, `Assets/Resources/Content/Data/PlaceDemands.json`, `Docs/PLACE-WORK-AND-PROGRESSION.md` |
| Trade and workers | `Docs/DesignLab/TRADE-ROUTE-RENEWAL.md`, `Docs/Verification/AutonomousTrade/Renewal/Sill/Curing/README.md`, `Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Curing.cs` |
| Field journeys | `Docs/Verification/WorkshopShift-2026-12-13/README.md`, `Docs/Verification/PeatWorksRelief/District/README.md`, `Docs/Verification/MachineSystems/SellaMixedBrace20261126/README.md` |
| Skill, fishing and shelter | Under `Assets/Scripts/Gameplay/` inspect `Skills/VaultTargeting.cs`, `Items/CastNetPart.cs`, `Items/FishBladeActions.cs`, `Items/ShadePart.cs` and `AI/Behaviors/StoopPart.cs` |
| Archive and canon | `Docs/MIDGAME-STILLLEAF-ARCHIVE.md`, `Assets/Resources/Content/Conversations/StillleafArchive.json`, `Assets/Scripts/Gameplay/World/StillleafCustody.cs`, `Lore/MYSTERY-LEDGER.md` |

The guided opening audit and old protected archive descent left gaps. Inspect the current driver before launching it. Some utilities choose their own default scenario, exit the Editor or have short timeouts. Use a separate ordinary player for long sessions and keep all test affordances out of the release.

**Begin now.** On a new assignment, confirm the project and baseline, play the current opening and start Phase 1. On resumption, reopen the first unfinished gate. Keep going until the five playable releases are verified or a concrete blocker prevents further work within the current phase.
