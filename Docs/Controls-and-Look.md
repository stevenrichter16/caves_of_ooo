# Controls and Look · change notes

Base `f3415adba6b1a32a7f9bb9070f210b518dcb93cd`. The only change since the V2 reference build was the specification. This is a Caves of Ooo interface change. No external parity claim.

## Plan

1. Audit dispatch and teach both routes, using the existing reader and boot log. Test the input method used to open help and the return path.
2. Show the next key in Focus or the footer. Test transitions against the live, visible subject and preserve action and combat guards.
3. Compare actual input routes and costs, then inspect the same flow in a private standalone player at two sizes. Record coverage and handoff here.

🟢 Existing reader, controller adapter, menu shortcuts and interaction handlers. 🟡 Startup log overflow, idle devices, stale targets, small viewports. ⚪ Gameplay changes, new art, remapping and simulation are outside this work. Use the existing UI fingerprint and avoid per-frame menu or action discovery. Use the isolated batch workflow with a private Unity cache and disposable product identity.

## Dispatch review

| Earlier guidance or assumption | Verified behavior at the base |
|---|---|
| Boot calls C talk | InputHandler.InteractInDirection opens the same picker as Look. Only the return state differs. MenuShortcutMap avoids fallback C on tools. |
| The reader always leads with controller help | F1 and Slash, LT + Menu and both menus converge in OpenControlsReader. Device presence alone cannot select a layout. |
| L is a direction everywhere | GetMoveInput excludes L. GetDirectionKeyDown accepts it east. QuestLogUI uses it for Learn. |
| G always opens a picker | TryPickupItem may take immediately, offer a picker or attempt container contents. |
| No ranged controls | V opens the slingshot picker. Reserved controller fire, reload and cell commands remain unavailable. |
| D opens a reader in Skills | SkillsScreenUI pages details. M then D opens the separate ability reader. |
| Only the sidebar log needs help | Region messages follow the boot summary. F2 already opens history from the world and Look. |
| All targets have a verb hint | WorldAffordanceQuery deliberately covers only verified families. Do not generate actions for display. |

## 1 · Reader and opening summary

The display table groups commands on 17 pages. `OpenControlsReader` captures the opening command once. A controller confirmation or LT + Menu leads with controller pages. The default, including a pointer or a mixed confirmation, is keyboard. AnnouncementUI uses the existing reader, keys, columns, colors, page buttons and return path. No change to the dispatch order. The last keyboard boot message teaches both routes. F1, Slash and Shift+Slash on supported layouts still work.

Unity EditMode in the worktree's private copy. Before the change, two of 24 onboarding cases failed on the old copy. After the change, 230 reader, onboarding, key and detail cases passed. 🔵 A page-boundary counter-check caught two extra wrapped pages. Shorter rows and a second run passed 71 cases including all four device variants. Counts overlap. 🧪 Native sizing and screen captures follow the HUD work. The private copy omits the editor MCP connection and its editor-only hooks and explicitly retains its Newtonsoft dependency at the locked version. No project settings or package changes ship.

## 2 · Persistent world guidance

Normal play keeps F1 and the two interaction sequences above the equipped slots. Focus identifies the suggested object and its available verb. C remembers only that suggestion and checks the same visible owner, cell, bearing and command every frame. Losing the suggestion leaves all directions usable. The hotbar prompt replaces the temporary log entry without touching previous messages. Look shows cursor controls, reach and surface restrictions. The menu names the destination of Esc or B, including a parent group. Local hints follow actual device input. Help keeps its original order and footer during a read.

🧪 The old guidance failed 13 of 54 focused cases. The first larger run passed 494 of 498. Two pixel checks required a graphics device. The other two failures also occurred on the unchanged base with graphics enabled. Unstocked damaged doors show a disabled repair with a shortage reason. The existing enabled-action assertion now runs with the required materials, and two new cases cover the shortage separately. No repair code changed.

🔵 The route comparison caught an incorrect test assumption about a VillageDoor starting closed. The fixture starts open and offers Close. With graphics, 564 of 564 EditMode cases passed, including the independent input matrix, bump versus deliberate Break, nested groups, two surfaces, stale suggestions, Chat and Pour, controller handling and map silhouette checks. A private standalone inspection also showed the opening summary survives the startup log and the menu shortcut for Open matches the selected action. Final native evidence follows.

## Controls coverage

The last column points to the in-game reference and, where useful, the live explanation. Page numbers follow keyboard order. With a controller opener, pages 15–17 come first and pages 1–14 follow. A slash between names means either key. **Then** means release and press the next key. **+** means hold together. The listed key on a menu row belongs to its current action. J and K substitute for Down and Up on row lists where indicated. Keypad Enter works where the handler accepts it, including Look and the world menu.

| Mode | Keys, alternatives or gesture | Effect and restrictions | Handler | Explanation |
|---|---|---|---|---|
| Continue, build, death | C / N, Up / Down or W / S, 1–9, Enter / Space, L / R at death | Continue when available or start new. Highlight a build then begin. Load a save or restart at death. | BootMenuController, StartingBuildMenuController, DeathScreenController | 13, startup cards |
| World help | F1 / Slash / ? on Shift+Slash layouts, Pause then Controls | Open the guide for free. Return to play or the same Pause selection. | InputHandler, Clarity, PauseMenuController | 1, 12, startup, hotbar |
| Movement | WASD, arrows, H west, J south, K north, numpad 4/2/8/6, Y/U/B/N or 7/9/1/3 | Walk, hold to repeat. Diagonals are NW/NE/SW/SE. A bump can attack, open a door or strike a chest. L opens Look. | GetMoveInput, ExecuteMovementStep | 1–2, boot |
| Wait | Period / numpad 5 | Wait one turn. Hold to repeat. | InputHandler, WaitOneTurn | 1 |
| Quick interaction | C then any direction, including L east or B southwest, Period / numpad 5 here, Esc | Open the local menu. C alone waits for input. Esc then L switches to Look. | HandleAwaitingTalkDirection, InteractInDirection | 1–2, Focus and footer |
| Look | L then direction then Enter, Period, Tab, Esc | Start here, move for free, open actions, recenter, switch overlapping surfaces or exit. Examine visible targets at range. Physical actions generally require reach on the same level. | HandleLookModeInput, OpenWorldActionMenuOrThrow | 1–2, cursor and footer |
| World actions, targets, harvesting | Up / Down or K / J, listed key or Enter, Left / Right, F1, Esc | Pick an owner or action, adjust options, focus finish, inspect, return to parent then play or Look. C chats only if offered. Break can destroy, work can spend turns. | WorldActionMenuUI, MenuShortcutMap, HandleWorldActionMenuInput | 3, named rows, details and Back |
| Pickup and storage | G / comma, Up / Down or K / J, row key, Enter / Space, Tab, 1, F1, Left / Right, G / Esc | Take here, possibly immediately. Pick a container or item. Tab takes all on pickup side. Read or take one when offered. Inspect, switch storage sides, craft or return. | TryPickupItem, PickupUI, ContainerPickerUI | 1, 3, 7, picker labels |
| Hotbar | 1–9 and 0, left / right bracket, Enter, direction or Esc | Use the assigned slot or cycle then use. A direction may cast immediately. Y / N answers a prompted attack. | InputHandler, TryActivateAbility, HandleAwaitingDirection | 4, named slots, aim strip |
| Ranged | V with slingshot, Throw on item, direction, Tab, F, Enter, Esc | Pick ammo or item. Aim at body or ground, toggle focus, confirm or cancel. A measured throw spends preparation then release turns. | InputHandler.Throwing, HandleThrowTargetingInput | 4, target preview |
| Placement and vault | Direction then Enter, Tab for pour amount, Esc | Aim a vault, move, panel, hoe or pour. Confirm or stop, including repeated work. | InputHandler.MovePicker, Vault | 4, target preview |
| Skills | X, Q / E, arrows or K / J, Tab, PgUp / PgDn or D forward, Enter, Left / Right, I, Esc / X | Switch discipline, browse, overview, page detail, review then cancel or learn with points. I assigns with arrows then Enter. Back out or close. | SkillsScreenUI | 5, review and slot controls |
| Abilities | M, Up / Down or K / J, Enter / Space, D, P, 1–9 and 0, R, Esc / M | Use, read, preview a rite, replace a slot, clear its binding or close. | AbilityManagerUI, HandleAbilityManagerInput | 5, ability and binding labels |
| Pack and equipment | I then Tab, arrows or H J K L, Space, F, Enter, E, Y / N, Esc / I | Start on Equipment. Cycle panels, move between body and gear, filter, choose or remove gear, approve or reject displacement, back out. | InventoryUI, EquipmentLedger | 6, pack footer and prompts |
| Inventory items | PgUp / PgDn, Home / End, Enter / E, shown action key, D, Slash, F1–F4, G, minus / equals, U / T | Page or jump, open actions, drop, search, inspect, read status, filter, sort, group, resize or open Tools / Tinkering. Text input takes precedence. | InventoryUI, DensePack, Clarity, LedgerPopups | 6, item popups and status |
| Tools | Up / Down or K / J, Left / Right or H / L, page keys, Home / End, Enter / E, R, G, Tab | Select, page detail or list, jump, choose action, recipes, group or return to equipment. | InventoryUI.Tools | 7, Tools footer |
| Tinkering and Crafting | T, B / M, F / B / P in Crafting, Up / Down or K / J, Space, C, Enter, Shift+Enter | Build or modify. Forge, brew or use recipes. Mark ingredients, clear, make, or batch in Forge / Brew. Materials are consumed. | InventoryUI, Crafting, PackRecipes | 7, recipe and ingredient labels |
| Craft with | Left when offered, row then Left / Right, Enter / Space, G / Esc | Select recipe and output destination, craft or return to storage. | PickupUI.CraftWith | 7, destination controls |
| Slots and outfits | Up / Down or K / J, Enter / Space or slot digit, Delete / X or panel Backspace, S on Loadouts, Enter, 1 / 2 | Open a grimoire picker or clear. Save a named outfit, select commands, wear A / B. Changing costs a turn. Empty removes gear. | InventoryUI, Loadouts | 8, current bindings and outfits |
| Text and counts | Letters, digits, space, dash, apostrophe, Shift where supported, Backspace, Enter, Esc, arrows, A | Edit, erase, accept or cancel. Change label fields and values. Adjust amounts with Left / Right or digits including numpad. A selects all. | InputHelper.TryAdjustQuantity, InventoryUI.Clarity, StorageLabels, Loadouts, InputHandler.RouteJournal | 6, 8, 9, quantity and name prompts |
| Dialogue | Up / Down or K / J, reply key or Enter / Space, Left / Right or page keys, F1, Esc | Finish revealing text before choosing. Page text, review a rental or back out when allowed. | DialogueUI | 9, reply letters and review |
| Trade | Tab, Up / Down or K / J, page keys, F1, R, Enter, M, Y / N, Esc, D | Change sides, browse, inspect, receipts, review, affordable count, choose then confirm or cancel. Y commits. Leaving deal mode clears the offer. | TradeUI | 9, review and quantities |
| Deals and parts | Enter / Right / L, Left / H, A, S, O, page keys, Y / N, P, Left / Right, Tab, Enter, Esc | Add, remove, mark stack, balance, review and commit or cancel. If offered, preview parts, choose missing or full order, flip plan then edit or back out. | TradeUI.DealKey, ShelterOrder | 10, offer and order controls |
| Site preview | Arrows, Enter, Tab, T then Enter, Esc | Shift plan, rotate door, flip, trace and save or back out. | InventoryUI.Shelter | 10, site controls |
| Journal | Q, Tab, L, Up / Down, Enter, Left / Right or page keys, R, Q / Esc | Cycle Quests, Notes and Learn. Start a lesson, show directions or stop following it. Page records, renounce lost quests on Quests or exit. | QuestLogUI, Learn | 1, 11, startup and journal |
| Travel | Shift+comma (<), Shift+Period (>) | Ascend or open world map at the surface. Move to a settlement (!) then enter, or descend. Input stops automatic stair walking. | InputHandler.TryUseStairs | 11, boot and travel log |
| Records and people | F4, T, F, Up / Down or K / J, Esc | Record, name or review routes and receipts. Toggle Thoughts. Read standings then close. | InputHandler.RouteJournal, ZoneRenderer, FactionUI | 11, route choices |
| Messages and progress | Equals / minus, F2, arrows, PgUp / PgDn, Home / End, Enter / Space, Esc, F3 in play | Scroll older / newer or read history from play or Look. Jump, advance or return. F3 reads progress in play. | TryHandleSidebarLogScrollInput, WorldLogHistoryUI, InputHandler | 12–13, history footer |
| Readers | Left / Right or page keys, Enter / Space, Tab where offered, Esc | Page, advance through close, switch details or return to overview or originating screen. | AnnouncementUI, InputHandler.Clarity | 1, 12, topic and footer |
| Pause and checkpoints | Tab / Esc, Up / Down then Enter, Left / Right, Esc, Tab, F5 / F6 | Select, adjust, back out or resume. Quick save or load. Loading loses unsaved progress. Save before quitting. | PauseMenuController, SaveLoadInputController | 1, 12, Pause and boot |
| Display | PgUp / PgDn or Mac Fn+Up / Down, F10, arrows, Enter / Space, Esc, F11, Shift+F11, backslash, backquote | Zoom, adjust spell effects, change view, previous 3D detail, previous sprites or CRT when available. | InputHandler, SpellFxSettingsPanel, Village3DControls, SpriteEnvToggleController, CrtToggleController | 13, settings |
| Pointer in world | Move then left click, throw buttons, right click while pouring | Aim and open in Look, activate a hotbar slot, aim or confirm throws and supported placement. Toggle aim or amount. | HandleLookModeInput, TryHandleHotbarInput, Throwing, MovePicker | 4, 14, aim controls |
| Pointer in menus | Hover, click row, option, confirm, tab, reply, button, outside world menu, scroll wheel, drag slider | Highlight and select. Build cards begin play. Some choices need confirmation. Trade can add or remove. Activate uses the selected ability. Page, scroll supported lists, back out, adjust effects. | WorldActionMenuUI, StartingBuildMenuUI, PauseMenuUI, InventoryUI, PickupUI, ContainerPickerUI, SkillsScreenUI, AbilityManagerUI, TradeUI, DialogueUI, QuestLogUI, AnnouncementUI, SpellFxSettingsPanel | 14 and local labels |
| Controller movement | Left stick, RT, hold RT, D-pad Up / Down, LT + D-pad Left / Right | Select freely. RT steps or waits with neutral stick. Release after danger. Stairs or map, zoom in or out. | NativeGamepadInput, HandleControllerWorldInput | 15–16, controller strip |
| Controller interaction | A or LT + A with stick, neutral A or LT + A, right stick, either stick / D-pad, A / RT, X, Y, B | Use indicated tile. Neutral uses context or offers nearby choices. Enter Look, aim, open menu, recenter, switch surfaces or return. | InputHandler.Controller, HandleLookModeInput | 15, Focus, cursor |
| Controller combat | LB, LT + LB, LT + RB, left stick then A / RT, B, Y, LB in throw aim | Attack indicated or nearest adjacent enemy. Force attack can provoke a neutral. Choose throw, confirm or cancel, switch body / ground or pour amount, toggle throw focus. | ExecuteControllerCommand, Throwing, MovePicker | 16–17, aim controls |
| Controller rest and travel | B, LT + B, Y, LT + Y, press left stick, LT + RT | Seek local recovery, select waits or rest, walk to edge, explore without auto-loot, list or highlight visible points. Danger and input stop travel. | InputHandler.Controller | 16, travel and wait choices |
| Controller abilities | D-pad Left / Right, X, LT + X, Y in Abilities then A, B, LT + D-pad Up / Down | Cycle and use. Open all abilities. Assign or clear an indicated slot or cancel. Only one hotbar page is available. | InputHandler.Controller, AbilityManagerUI | 17, named slots |
| Controller menus | Menu, View, LT + Menu, D-pad / left stick, A, B / View, Y / Menu, X, LB / RB, right stick, LT + RT | Character, Pause or help. Browse, accept, return, switch tabs or take all. X opens local secondary commands. Shoulders move sideways or change disciplines. Page readers and inspect items. A / X continue or begin, load or restart. | NativeGamepadInput.KeyForPress, InputHandler.Controller, Clarity, individual menus | 15–17, local prompts |
| Debug only | F12, separate development build commands F7–F9 | Player debug toggle lasts until disabled or loaded. Developer dumps, dismemberment and debug crafting require DevMode and stay outside the playable list. | DebugInvincibility, InputHandler | 13 for F12 only |
| Reserved | Controller RB in play, right stick click, LT + right stick click | Fire, reload and cell replacement unavailable. Keyboard V still works with an equipped slingshot. | ExecuteControllerCommand | 4, 17 and unavailable messages |

## 3 · Final verification

[Native walkthrough and all 17 pages](Verification/ControlsAndLook/README.md) · [Reproducible test filter, counts and menu comparisons](Verification/ControlsAndLook/results.json)

- **Automated** — Unity 6000.3.4f1 EditMode with graphics. The focused run passed **898 of 898** across 45 fixtures, including 25 interaction guide cases and five reader cases. After matching the Activate button on the mouse page, an overlapping reader recheck passed **64 of 64** and the full native sequence was captured again. A page-boundary check caught an extra line on the mouse page during polish. The corrected reference keeps all groups on individual pages. The 80-column test checks actual glyphs for Enter, Esc, recentering and distance advice.
- **Wider check** — An earlier, broader selection passed 1,338 of 1,339. The unrelated inventory icon assertion also failed on the unmodified base for FreightBox, HingedTimberDoor and TimberWallPanel. The 898-case selection omits that 442-case inventory fixture and adds the compact hotbar check. Totals overlap. No icons or icon assertions were changed.
- **Native** — Standalone macOS, separate build directory, cache, save path and preference identity. The final build reported zero errors and four warnings. The player completed the walkthrough without a gameplay exception. Unity printed thread and ComputeBuffer cleanup warnings on exit. A private test component drove real dispatch using virtual devices. It supplied the comparison objects after startup. The build helper, input component, disposable settings and saves stay outside the branch.
- **Rendered results** — 59 frames at 1280 × 800 and six at 1024 × 640. Inspected the initial screen, page order, legibility, log scrolling, prompt changes, diagonal and underfoot choices, controller prompts, cancellation, long names and rain. The normal strip stays available after log overflow. Period is spelled out on the main strip. Long names wrap in Focus and the example menu title fits at the smaller size.
- **Route comparison** — C then D, C then Right and L then Right then Enter all selected Open on the same chest. The default row, shortcuts, rendered menu region and subsequent contents region matched across routes. The player stayed at (40, 12), tick 10, energy 1,000. Chest HP stayed at 14 with one dagger inside. Choosing Open showed the contents. Bumping and deliberately selecting Break both did damage in separate disposable tests.
- **Other targets** — The two routes matched for Chat on one villager, Harvest on one plant and Open on one underfoot chest. Native group cancellation returned to the parent before leaving the menu. A moving chest lost its suggestion. The pile summary, target picker, individual item, loose item, door, terrain, hidden cell guidance and overlapping levels were exercised in EditMode. No hint gathers actions. Shortcuts in the current menu remain authoritative.
- **Limits** — This was a scripted functional check. No physical controller, hardware keyboard layout survey or uncoached player study was used. The full mouse and secondary command list was audited against handlers with focused test coverage. The native pass concentrated on the high-risk transitions. Pointer actions and every secondary menu were not individually replayed in the standalone player. The UI remains a sequential reader.

## 4 · Controls V2 follow-up

The follow-up started at `4940d2a95`. All three findings reproduced there.

| Finding | Correction | Checks |
|---|---|---|
| Look hid the tracked objective and its marker | Keep the existing guide and gold outline separate from the cursor. Adapt the next step in Look, hide it for menus and restore it on return. | Supper at Sill and From book to workbench, moving the cursor, visibility loss and recovery, removal, changes in eligibility and cancellation |
| The repeat timer dropped fresh keyboard presses | Let new presses through for C, Q, L and their direction, journal and world menu inputs. Ignore held directions and wait keys on return until released. | Separate keyboard events at 30, 60, 100, 150 and 250 ms with the production 120 ms movement and 100 ms wait delays. Tested overlapping keys, movement into C, the chest, underfoot, southwest, Esc then L and Q then L. |
| Generic directions were wrong on the player's tile | Distinguish interaction targets from navigation markers. Use the same bearing keys as Focus and the C prompt. Show Period here, Enter on the selected nearby tile in Look and device-specific instructions on a controller. | All eight bearings and underfoot matched actual dispatch. A distant book gave walking guidance. The directions updated as the book and player moved. |

Unity EditMode passed 348 input checks, 322 guide and related regression checks and 13 final checks after adding eligibility revalidation when entering and leaving Look. The runs overlap, covering **627 distinct cases** including **63 new cases**. At the base, 25 of the first 42 timing cases and all 16 initial guide cases failed. The later tests also guard against carrying a direction or wait key out of a menu. Timing cases use real keyboard state events and adjust elapsed time deterministically.

One isolated macOS build ran a fresh Classic game at 1280 × 800 with virtual keyboard and gamepad input. The walkthrough placed a stocked chest and a ground book. C then D then Enter took 17.5 ms and 58.3 ms between presses. The menu selected Open and showed the contents with the chest still at 14 HP and its one item intact. C then Esc then L reached Look. Q then L reached Learn in 25 ms. The player stayed at (40, 12), tick 10 and 1,000 energy throughout. No gameplay exception occurred. The four compiler warnings and Unity shutdown warnings also occurred in the original run. Separate input frames were tested. No input queue, physical device study or simulator run was involved.

[Journal](Verification/ControlsAndLook/Followup/01-journal.png) · [East](Verification/ControlsAndLook/Followup/02-east.png) · [Enter Look](Verification/ControlsAndLook/Followup/03-look.png) · [Select the book](Verification/ControlsAndLook/Followup/04-selected.png) · [Menu](Verification/ControlsAndLook/Followup/05-menu.png) · [Underfoot](Verification/ControlsAndLook/Followup/06-here.png) · [Southwest](Verification/ControlsAndLook/Followup/07-southwest.png) · [Controller](Verification/ControlsAndLook/Followup/08-controller.png) · [Removed target](Verification/ControlsAndLook/Followup/09-removed.png)

## 5 · Competing suggestions after C

Previously the quest guide could point east to a recipe book, then C could suggest a different object to the west. C now checks the tracked lesson's interaction first. Only a visible, eligible interaction on the same level within one tile qualifies. Walking destinations and inventory steps leave the ordinary suggestion in place. The prompt rechecks the chosen target while waiting. Losing it leaves a neutral prompt. The player can still choose any direction, choose their tile or cancel.

Seven of eleven new cases reproduced the conflict on `39026b0d8`. All **124 focused EditMode checks passed** after the correction, including the new cases, all nine bearings, rapid input, held keys, cancellation and Look. This selection overlaps the earlier runs.

One isolated macOS walkthrough at 1280 × 800 used a tracked recipe book east and an ordinary chest west. Repeating C kept the book prompt. D opened the book menu and a separate C then A opened the chest menu. Removing the book during selection cleared the suggestion. Position, turn and energy stayed unchanged.

[Before C](Verification/ControlsAndLook/Competition/before-C.png) · [After C](Verification/ControlsAndLook/Competition/after-C.png) · [Book menu](Verification/ControlsAndLook/Competition/book-menu.png) · [After removal](Verification/ControlsAndLook/Competition/invalidated.png)

## Independent playtest handoff

The verified `feature/controls-v2-followup` revision is a candidate for a separately authorized Phase 4. Keep Phase 3 and its pinned build intact. Treat this UI as a changed condition and match build, starting circumstances and available guidance for direct comparisons.

Begin in normal play near one eligible object. Later, once the original cue has left view, offer a different nearby subject. Observe whether the player finds help, uses the intended sequence, reaches the correct menu, makes a choice, returns to help or independently reuses a route. Record mistaken bumps, recovery and unresolved outcomes separately. Merely opening a menu does not establish completion. Look for later independent reuse as evidence of learning.

Use only the guidance a human sees in the game. Keep keys, solutions, hidden targets and successful sequences out of prompts and memory. No simulator run, baseline change or study was performed here.
