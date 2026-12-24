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
