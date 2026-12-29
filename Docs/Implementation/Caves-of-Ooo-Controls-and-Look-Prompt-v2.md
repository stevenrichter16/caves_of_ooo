# Caves of Ooo · Controls and Look mode · V2 revised

## Assignment for the game development agent

Implement, test and commit this player-facing change in the Unity game. A newcomer should be able to find help, tell what a key will do on the current screen and choose either of these routes without outside instructions.

> **Two ways to interact**
>
> **Quick interaction** — Press **C**, then a direction. Use **Period** for your own tile.
>
> **Look** — Press **L**, move the cursor to the tile and press **Enter**.
>
> Either route opens the same actions for the same eligible nearby tile. In Look you can check the target before choosing.

Use the game’s existing visual style and key labels. Keep fast input fast. Teach the controls while leaving the player to discover the world’s rules. A direction by itself may move, open a door or strike a chest. A hint for a menu must make the sequence unmistakable.

### Start independently of the simulator

- Start on Steven’s instruction. This game task can run alongside Phase 3.5 or after it closes. Work independently. This assignment does not authorize Phase 4. Fetch the latest `origin/main`, record its SHA and use a separate worktree with a fresh game branch such as `feature/controls-and-look-v2`. Follow the repository’s applicable instructions. The reference build was `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d`. Check for changes.
- Preserve gameplay, bindings, save format, input priority and action costs. Scope changes to presentation, help content and focused tests. Avoid a new input system, remapping UI or mandatory tutorial.
- Keep `feature/player-simulator`, `Tools/PlayerSimulator`, pinned builds, private recordings, ten-hour evidence, accounts, saves and preferences untouched. Use the game worktree’s own Unity project cache and output directory, with a disposable test identity and separate save and preference domains. Never claim another editor’s lock, quit another session or inject desktop-wide input. If Unity is busy, do the independent work first and resume the focused checks when safe.
- No simulator or external inference calls, simulator prompt edits, repinning or direct merge to main. Limit scope to controls and their presentation. Keep the wider Focus redesign, inventory quest reminder, combat RNG and recovery work separate.

## 1. Verify the controls players can actually use

Start with `Assets/Scripts/Presentation/`. Trace `UI/ControlsReference.cs`, `Bootstrap/GameBootstrap.cs`, `Input/InputHandler.cs`, the Clarity and Controller partials, Pause, and the individual menu handlers. Compare the displayed list with the handler that actually consumes each input. Look for omissions such as T for Thoughts and F for faction standings. Check the current implementation before writing copy.

Keep one compact coverage table in the change notes. Record the mode, key or gesture, alternate inputs, effect, important restrictions, handler and where the player sees the explanation. Include controller and existing mouse actions. Cover all supported player controls, including secondary commands. For each control, explain the effect in the game itself. A coverage table alone cannot satisfy this requirement. For dynamic shortcuts and player-assigned slots, explain the general rule and label the current action at the point of use. Keep developer-only, reserved and unavailable functions separate from playable controls. Flag any discrepancy you cannot resolve from code and tests.

Proceed directly from this audit to implementation. Reuse the current reader, shared descriptions and existing input handlers.

## 2. Teach both routes where players will see them

Update the existing boot summary, controls reader and contextual guidance. Replace the opening shorthand that calls C “talk.” Show that Look can replace C for nearby interactions. Make help and both routes discoverable from the first playable screen after character selection. Check what is still visible once other startup messages arrive. Keep the tested four-message keyboard boot limit and controller-specific guidance.

- **Normal play.** For example, “F1 Controls · C then direction · L Look then Enter for actions” can wrap across the existing guide and footer. Put the full two-route explanation above on the first keyboard help page. Keep a quiet way to rediscover help after the opening log scrolls.
- **After C.** Keep the direction prompt visible until selection or cancellation. Carry the suggested bearing forward when it is still valid. Make the next key clear, keep every valid alternative available and include Numpad 5 for underfoot in the reference. Here L selects east. To enter Look from this state, cancel with Esc first. Repeated C must never select the suggestion automatically.
- **In Look.** Show “Look · Arrows move cursor · Enter actions · . recenter · Esc exit” where valid. In the reader explain that the cursor starts on your tile, and moving it costs no turn. For a visible distant target, explain that you can examine it from afar and usually need to move closer to act. Respect visibility, level, target and reach restrictions.
- **Menus and cancellation.** Replace the guidance immediately when a menu opens. Restore the correct mode on return, including any nested Back step. Leave message history intact. An unavailable target must never retain an outdated instruction.

### Example · A chest immediately east

Use the existing Focus area or footer. These examples assume a single eligible chest on that tile. Adapt the wording to the measured space and supported glyphs. Give the object, key and result priority.

| Moment | Suggested player-facing copy | What must remain true |
|---|---|---|
| Beside the chest | **Chest · C then D for actions** | Keep the Open verb visible as a menu option when available. D alone can strike the chest. |
| After C | **D east · Any direction · . here · Esc cancel** | Keep the suggested key legible without locking the target. If no valid suggestion exists, show the generic direction prompt. |
| After L, then Right | **Chest · Enter for actions** | The player stays put. The cursor shows which tile is selected. |
| At the action menu | **Open** alongside its real shortcut if offered | Neither route silently opens, damages or loots the chest. |

Replace compact sequences such as `C, D: menu / open` throughout the relevant keyboard hints. Use “then” for successive keys and “+” only for keys held together. Keep the available verb and specific harvest text, warnings, target details and map readable. Avoid permanent panels, animated markers, repeated log messages and timer-only guidance.

**Implementation detail.** Trace `WorldAffordanceQuery` in `Assets/Scripts/Gameplay/Interaction/`, `InputHandler.QueryWorldAffordance`, `ZoneRenderer` and `SidebarTextFormatter.FormatActionHint`. The ordinary action cue currently disappears in `AwaitingTalkDirection`. Show a separate, read-only prompt for that input state in the existing UI. Keep the normal action and combat cue guards intact. Recheck any suggested target against the current visible world. If it moved, drop the stale name and bearing. Refresh on input-state changes even when no turn passes. Never run an action, reveal unseen targets or gather a menu just to draw a hint.

## 3. Make the reference easy to scan

Keep F1 and Slash in normal play, the existing ? shortcut on supported layouts, Pause → Controls and controller access. Reuse the reader and its paging and return behavior. Put essentials for the input method used to open it on the first visible page. Plugging in an idle controller must not bury keyboard help. Keep both sets available, use a stable fallback for mixed input and avoid reshuffling a page while it is being read.

Group remaining entries by task. Cover movement, waiting, targeting, combat, Look, interaction, pickup, equipment, harvesting, crafting, dialogue, trading, skills, abilities, hotbar, quests, Learn, travel, menus, zoom, saving and loading. Use short verb-led descriptions. State what happens immediately and the next input, if any. Mention important costs and destructive effects. Explain paging and returning. Keep advanced details in the reader.

Verify these context changes explicitly.

| Input | Examples the reference must distinguish |
|---|---|
| L | Enter Look from normal play. Move the cursor east in Look. Select east after C. Open Learn in the quest journal. |
| C | Choose a nearby tile. In the action menu, Chat only when offered. Show the current menu shortcuts. If Chat disappears when someone moves, never suggest C for Pour. |
| G or comma | Pick up from your own tile. Explain the item picker when applicable. |
| Direction alone | Move or bump a target. Explain the possibility of a strike on a breakable object, including a chest. |
| T and F | Toggle Thoughts or open faction standings in normal play, respectively. |
| Period | Wait in the world, select underfoot after C, recenter in Look. Distinguish Shift+Period for travel. |
| F1 and Slash | World help, F1 details in supported item menus, Slash search in inventory. |
| Enter | Open actions in Look, confirm a menu choice, finish revealing dialogue or select a reply depending on timing. |
| Tab and Esc | Explain Pause in normal play. Distinguish Tab for taking all in the supported pickup prompt, cycling journal tabs or switching Look surfaces. Describe the local Esc destination. |

Include a compact direction key. Label Y, U, B and N as northwest, northeast, southwest and southeast in keyboard direction prompts. “C then B” selects southwest. Include equivalent numpad inputs. Separate controller direction selection from actually taking a step. Preserve world-map, settlement, quest and controller guidance.

## 4. Prove the player can follow the instructions

Use focused existing tests and one short isolated native walkthrough where feasible. Exercise real input dispatch for each high-risk mode change. Reuse fixtures for the target matrix and avoid a separate build per case.

1. With an eligible chest east, compare C then D, C then Right, and L then Right then Enter from the same initial state. Verify the same target, available actions and default selection. Check that menu entry leaves the chest, contents, turn and energy unchanged. From each route, deliberately choose Open and verify the same result. In a separate disposable case verify that direction alone retains its normal bump behavior and that deliberate Break still works.
2. Verify that the correct second key stays visible through an unrecognized input. Select a different valid bearing. Check C then B for southwest, C then L for east and C then Esc then L for Look. Canceling the top-level menu after C returns to normal play. After Look it returns to the cursor, then Esc exits. Preserve nested Back behavior.
3. Repeat the comparison for an adjacent NPC, loose item, pile, plant and actionable terrain. Check C then Period against L then Enter underfoot on an eligible tile. For a pile, compare target pickers before comparing actions. Do not assume identical results across different targets or world states.
4. Check a distant visible target, an unseen tile and a different level where available. Verify reach restrictions and that moving or recentering the Look cursor changes neither position, turn nor energy. Test a target that moves away and confirm outdated prompts disappear.
5. Open help directly and from Pause. Verify reading, paging and closing preserve the appropriate return screen, selection and game state. Verify F1 item details, Slash inventory search, L for Learn the pickup-specific Tab shortcut, T for Thoughts and F for faction standings. Exercise keyboard-only, controller-only and keyboard with an idle controller.
6. Inspect the rendered UI at 1280 × 800 and a supported smaller size. Check long target names, diagonal and underfoot hints, rain, wrapping, scrolling, overlap, cancellation and prompt removal. Verify that the first playable screen and first help page are legible at native scale.

Extend relevant tests such as `WorldAffordanceQueryTests`, `WorldAffordanceUiTests`, `AlphaOnboardingTests`, `NavigationDiscoveryTests`, `GameAuditLookKeyAdversarialTests`, `InputHandlerLookModeTests`, `QudControllerHelpTests` and the FiftyClarity reader tests. Update copy expectations without weakening the behavioral assertions. In particular, keep the ordinary action cue suppressed during direction selection and verify the new prompt separately. Test against real behavior independently of the text table.

## 5. Deliver the game change

Commit tested changes on the isolated game feature branch. Return its name, base and tested commit SHAs, the compact coverage table, tests and results, unresolved gaps and a short comparison of the routes. Include native screenshots of the opening, first keyboard help page, C prompt, Look prompt and the chest comparison. Include both routes to the same NPC and plant. Reuse a single walkthrough for captures. Report any missing checks honestly. Do not declare a build verified from source inspection alone.

### Handoff for a future separately authorized playtest

Leave the tested game SHA as a candidate for Phase 4. Adoption belongs to the simulator agent under separate authorization. Preserve the Phase 3 baseline. A changed UI is a new build condition, so any direct comparison needs matching conditions.

In the handoff, propose one uncoached encounter. Begin in normal play near an interactable object with both routes available. Later offer a different nearby target after the original cue leaves view. Track whether the player discovers help, follows the sequence, reaches the intended menu, returns to help or independently reuses either route. Record mistaken bumps, recovery and unresolved outcomes separately. Distinguish opening the menu from completing a choice. A scripted pass establishes functionality. Evidence of learning requires later behavior.

Use only the in-game guidance available to human players. Never inject a key guide, solution, hidden target or successful sequence into Astra’s prompt or memory. Do not run this study as part of the game assignment.
