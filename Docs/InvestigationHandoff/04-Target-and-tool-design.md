> **Historical reference only** · Codex conversation `01a29c13-e0b3-7b73-9c86-c3734acc6032`. These are the earlier investigator’s final reports from `codex/npc-mystery-thread` at `3251a66127867a6b73a1a1ffed494c15337fde77`. Steven’s current prompt governs permissions, scope and priorities. Statements about read-only investigation or Unity restrictions below describe the earlier pass. Claims, examples and suggested changes need independent checking. Repo links point at that historical revision. Local concept images are illustrative.

**I'd build this around the existing Focus panel and interaction menu.** The player should be able to start with something in the world and discover what their possessions allow them to do to it.

I generated six mockups using actual Caves of Ooo screenshots as references.

## 1. Discovering a possibility

[View the item-specific mockup](Mockups/exec-2a8b05ff-9c51-4ca7-9b89-b15ed80d2ebe.png) · [Compare the minimal alternative](Mockups/exec-47424914-04ca-4c45-9dab-bd78f5eefb75.png)

I prefer the version showing **Liquid flask · Water**.

Imagine inspecting a snake and noticing your water flask listed beneath it.

*Wait, why is my water flask relevant to this snake?*

That's exactly the thought I want the interface to provoke. The alternative showing “1 pack action” is cleaner, but considerably less interesting.

## 2. Exploring the possibility

[View the Drench interaction mockup](Mockups/exec-1f155ba5-974a-4aaa-b326-fbb024b189d1.png)

Pressing `C` exposes the applicable carried tools alongside ordinary interactions.

The selected action communicates:

- What you can do.
- Which exact item you're using, including its custom name.
- How much it consumes.
- How much time it costs.
- Its immediate physical consequence.

I would deliberately leave out any mention of Shattered Rime, frost weapons or possible combinations.

The player gets to make those connections.

## 3. Understanding the result

[View the aftermath mockup](Mockups/exec-4f73ef3e-eb16-44c7-a9ea-a490de3dc298.png)

The snake becomes visibly Wet. Its Focus panel explains that wetness conducts electricity. The log identifies the affected creature and the water consumed.

This is where the player acquires knowledge they can use somewhere else.

## 4. Choosing between applicable tools

[View the burning NPC mockup](Mockups/exec-6388a411-d9c3-4626-ab5f-f193412c7369.png)

This is probably my favorite example.

The player encounters Kesset burning and selects **Put out fire**.

| Carried tool | Cost | Consequence |
|---|---|---|
| Liquid flask | 1 water | Leaves Wet |
| Fire clay | 1 clay | Adds no water |

Both solve the immediate problem. Their secondary consequences differ.

A knowledgeable player might deliberately preserve their clay, conserve drinking water, or avoid making Kesset vulnerable to electricity.

That's a meaningful decision emerging from existing mechanics.

## 5. Discovering environmental interactions

[View the brine-covered ground mockup](Mockups/exec-9d9df509-0dd0-4e4b-a646-ab7f68ab27ec.png)

This is how I would handle targets with considerably more possibilities.

The existing interaction menu already supports many of these actions. I'd improve its organization by giving carried tools a visually distinct section, recognizable item icons, consistent verb placement and aligned resource costs.

## The rules I'd establish across the entire game

| Situation | Recommended behavior |
|---|---|
| Looking at an applicable target | Quietly surface relevant carried items |
| One applicable tool | Show the action directly |
| Multiple tools accomplish the same thing | Group them under one verb |
| Multiple distinct applications | Give them individual action rows |
| Item is temporarily unusable | Explain the restriction when investigated |
| Action would provoke someone | Explicitly warn before commitment |
| Player lacks the relevant item | Generally leave the possibility undisclosed |
| Player completes an experiment | Show its immediate consequences and resource expenditure |

**My strongest caution is against turning every target into a shopping list of solutions.**

I wouldn't put persistent backpack icons above every creature, plant, machine and puddle. I'd reserve these cues for deliberate inspection or interaction.

I'd also ensure the inventory and target menus use the same underlying interaction rules. Something that works through the inventory should generally be discoverable through its intended target.

The ideal outcome is that acquiring an unfamiliar item makes the player excited to revisit familiar places, wondering what new possibilities they might discover there.

That's the form of progression your philosophy describes.

---

All six images are ImageGen concept mockups based on archived gameplay screenshots. Their layouts and wording are proposed designs. I made no project changes, worked from the non-main worktree, and did not use Unity or Unity MCP.
