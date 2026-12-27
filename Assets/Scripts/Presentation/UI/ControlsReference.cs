using System;
using System.Collections.Generic;

namespace CavesOfOoo.Rendering
{
    /// <summary>Display only. Each group fits one announcement page in both renderers.
    /// A null key is a heading, an empty key is unlabelled explanatory text.</summary>
    public static class ControlsReference
    {
        public struct Row
        {
            public string Key;
            public string What;
            public Row(string key, string what) { Key = key; What = what; }
        }

        private static Row Heading(string title) => new Row(null, title);
        private static Row Note(string text) => new Row("", text);

        private static readonly Row[][] Keyboard =
        {
            new Row[]
            {
                Heading("Controls  /  Keyboard"),
                Heading("Two ways to interact"),
                new Row("C then direction", "Open actions next to you."),
                new Row("C then Period", "Open actions on your own tile."),
                new Row("L", "Start Look on your own tile."),
                new Row("Then arrows", "Move the cursor. No turn passes."),
                new Row("Then Enter", "Open actions on the selected tile."),
                Note("Look can replace C for the same nearby actions."),
                Note("Use Look to check a target before choosing."),
                Heading("Getting around"),
                new Row("WASD / arrows / numpad", "Move (hold to repeat)."),
                Note("Bump enemies to attack. A step may open a door"),
                Note("or strike a breakable object, even a chest."),
                new Row("Period / Num 5", "Wait one turn. Hold to repeat."),
                new Row("G / comma", "Pick up underfoot."),
                new Row("I", "Open inventory and equipment."),
                new Row("Q", "Open quests. Then L for Learn."),
                new Row("Tab / Esc", "Pause. Choose Controls for help."),
                new Row("F1 / Slash / ?", "Open this guide in play."),
                new Row("Left / Right", "Turn pages. Esc returns."),
            },
            new Row[]
            {
                Heading("Directions and Look"),
                Heading("Use these to walk, aim or move the Look cursor"),
                new Row("North", "W, Up, K or numpad 8"),
                new Row("South", "S, Down, J or numpad 2"),
                new Row("West", "A, Left, H or numpad 4"),
                new Row("East", "D, Right, numpad 6. L only to aim."),
                new Row("Y / numpad 7", "Northwest"),
                new Row("U / numpad 9", "Northeast"),
                new Row("B / numpad 1", "Southwest. Try C then B."),
                new Row("N / numpad 3", "Southeast"),
                Note("L moves east in Look and picks east after C."),
                Note("After C, Period or numpad 5 picks your tile."),
                Note("After C, press Esc then L to enter Look."),
                Heading("In Look"),
                new Row("Period", "Recenter on yourself."),
                new Row("Tab", "Switch surfaces where they overlap."),
                new Row("Enter", "Open actions on a visible target."),
                Note("Examine from afar. Move closer to act on most"),
                Note("things. Use steps to reach another level."),
                new Row("Esc", "Leave Look and return to play."),
            },
            new Row[]
            {
                Heading("Actions and pickup"),
                Heading("On a tile"),
                new Row("Up / Down", "Choose a row. K / J also work."),
                new Row("Enter", "Select the target or run the row."),
                Note("Use each row's key. C chats only on a Chat row."),
                new Row("Left / Right", "Change options. Left focuses finish."),
                new Row("F1", "Read details where offered."),
                Note("Select Harvest where offered to gather a yield."),
                Note("Break can destroy a target. Acting can cost time."),
                Note("Esc backs up, then returns to play after C"),
                Note("or to the cursor after Look. Esc exits Look."),
                Heading("G or comma on your tile"),
                Note("Pick up a lone item immediately. For a pile,"),
                Note("pick a row or use its key. With containers, G"),
                Note("can empty one or ask which to empty."),
                new Row("Enter / Space", "Take or store the highlighted item."),
                new Row("Tab", "Take all on the pickup side."),
                new Row("1", "Read or take one where shown."),
                new Row("Right / Left", "Store / contents or Craft with."),
                new Row("G / Esc", "Close the picker and resume play."),
            },
            new Row[]
            {
                Heading("Combat and targeting"),
                Heading("Hotbar"),
                new Row("1 to 9, 0", "Use the ability in that slot."),
                new Row("[ or ]", "Select previous or next slot."),
                new Row("Enter", "Use the selected ability."),
                Note("Some abilities fire immediately. Others ask for"),
                Note("a direction. Press it to act or Esc to cancel."),
                new Row("Y / N", "Confirm or refuse a prompted attack."),
                Heading("Throwing and aiming"),
                new Row("V", "Pick ammo for an equipped slingshot."),
                new Row("Throw", "Choose this on an item to aim it."),
                new Row("Arrows", "Move the target. Enter confirms."),
                new Row("Tab", "Switch body or ground aim."),
                new Row("F", "Switch broad or focused aim."),
                Note("Measured throws cost one turn to prepare and"),
                Note("one more to throw. Confirm again to release."),
                new Row("Esc", "Cancel. Spent turns stay spent."),
                Note("For vault, move, hoe, panel or pour targets,"),
                Note("aim then Enter to act. Esc stops repeated work."),
                new Row("Tab", "Switch one / all when pouring."),
            },
            new Row[]
            {
                Heading("Skills and abilities"),
                Heading("X opens Skills"),
                new Row("Q / E", "Switch disciplines."),
                new Row("Arrows", "Browse. K / J also move up / down."),
                new Row("Tab", "Toggle the overview."),
                new Row("PgUp / PgDn", "Read details. D pages forward."),
                new Row("Enter", "Enter the tree or review a purchase."),
                new Row("Left / Right", "Cancel / Learn. Enter confirms."),
                Note("Learning spends points. Check the price first."),
                new Row("I", "Choose a slot with arrows then Enter."),
                new Row("Esc / X", "Cancel a choice or close Skills."),
                Heading("M opens Abilities"),
                new Row("Up / Down", "Select an ability. K / J work too."),
                new Row("Enter / Space", "Use it. Follow any aiming prompt."),
                new Row("D", "Read full details."),
                new Row("P", "Preview a rite. Aim if asked."),
                new Row("1 to 9, 0", "Assign to that slot, replacing it."),
                new Row("R", "Clear this ability's binding."),
                new Row("Esc / M", "Close Abilities."),
            },
            new Row[]
            {
                Heading("Inventory and equipment"),
                Heading("I opens Equipment. Press Tab for Inventory."),
                new Row("Tab", "Cycle panels. I closes the pack."),
                new Row("Arrows / H J K L", "Browse rows or switch panels."),
                new Row("PgUp / PgDn", "Jump a page. Home / End go to ends."),
                new Row("Enter / E", "Open item actions like Equip or Use."),
                new Row("D", "Drop a carried item or pick quantity."),
                new Row("Slash", "Search Inventory. Type to filter."),
                new Row("Backspace", "Erase. Enter keeps the filter."),
                new Row("Esc", "Leave search, clear filters or exit."),
                new Row("F1 / F2", "Item or recipe details / status."),
                new Row("F3 / F4", "Choose a category / sort order."),
                new Row("G", "Group or split matching rows."),
                new Row("- or =", "Shrink or grow pack text."),
                new Row("U / T", "Open Tools / Tinkering from items."),
                Heading("Equipment"),
                new Row("Space", "Switch body slots and available gear."),
                new Row("F", "Toggle gear that fits the slot."),
                new Row("Enter", "Choose or place gear. E removes it."),
                new Row("Y / N", "Accept or refuse gear displacement."),
            },
            new Row[]
            {
                Heading("Tools and crafting"),
                Heading("In Inventory, U opens Tools"),
                new Row("Up / Down", "Browse tools. K / J work too."),
                new Row("Left / Right", "Page details. H / L work too."),
                new Row("PgUp / PgDn", "Page list. Home / End jump to ends."),
                new Row("Enter / E", "Open actions. R opens recipes."),
                new Row("G / Tab", "Group items / return to Equipment."),
                Heading("Tinkering and crafting"),
                new Row("T", "Open Tinkering from pack or gear."),
                new Row("B / M", "Build or modify. Enter acts or picks"),
                Note("a target. Select a row with Up / Down or K / J."),
                new Row("F / B / P", "In Crafting, Forge / Brew / Recipes."),
                new Row("Space", "Compare materials on a gear recipe."),
                Note("In Forge or Brew, Space marks ingredients."),
                new Row("C", "Clear ingredient choices."),
                new Row("Enter", "Craft with the selected materials."),
                new Row("Shift+Enter", "Make a batch in Forge or Brew."),
                Note("At a box, use Craft with and pick a recipe."),
                Note("Left / Right sets destination. Enter makes it."),
                Note("Esc or G returns to the container."),
            },
            new Row[]
            {
                Heading("Slots, outfits and labels"),
                Heading("Inventory abilities panel"),
                new Row("Up / Down", "Pick a slot. K / J work too."),
                new Row("Enter / Space", "Open its grimoire picker."),
                new Row("1 to 9, 0", "Open that slot's picker directly."),
                new Row("Delete or X", "Clear slot. Backspace on panel too."),
                Heading("Loadouts"),
                new Row("S", "Save the outfit under a name."),
                new Row("Enter", "Open commands for the selected set."),
                new Row("1 / 2", "Wear prepared A / B. Changes cost"),
                Note("one turn. An empty set removes worn equipment."),
                Heading("Text and quantities"),
                Note("Type names with letters, numbers, space, dash"),
                Note("or apostrophe. Backspace erases. Enter saves."),
                Note("Storage labels use Up / Down for fields, Left /"),
                Note("Right to change, Shift for capitals or symbols."),
                new Row("Esc", "Cancel editing."),
                new Row("Left / Right", "Change quantity where shown."),
                new Row("Digits / numpad", "Type a count. Backspace erases."),
                new Row("A", "Choose the whole quantity."),
            },
            new Row[]
            {
                Heading("Dialogue and trade"),
                Heading("Choose Chat when offered"),
                new Row("Space", "Finish text without choosing a reply."),
                new Row("Enter / letter", "Reveal text, then reply. Or click."),
                new Row("Up / Down", "Choose reply. K / J work too."),
                new Row("Left / Right", "Page long text or use PgUp / PgDn."),
                new Row("F1", "Review a rental offer when shown."),
                new Row("Esc", "Back out if the conversation allows."),
                Heading("Trading"),
                new Row("Tab", "Switch sides. Up / Down browse."),
                new Row("K / J", "Browse. PgUp / PgDn jump rows."),
                new Row("F1 / R", "Item details / trade receipts."),
                new Row("Enter", "Review a direct purchase or sale."),
                new Row("M", "Set affordable count where shown."),
                new Row("Up / Down", "Pick yes or no then press Enter."),
                new Row("Y", "Confirm the exchange immediately."),
                new Row("N / Esc", "Cancel review. Esc leaves trade."),
                new Row("D", "Toggle deal mode at a dram trader."),
                Note("Leaving deal mode clears your offer."),
            },
            new Row[]
            {
                Heading("Deals and plans"),
                Heading("Build an offer"),
                new Row("Enter", "Add one unit of the selected item."),
                new Row("Right / L", "Add one unit. Left / H removes one."),
                new Row("A", "Mark or clear the entire stack."),
                new Row("S", "Balance the offer with salt."),
                new Row("O / X", "Review offer. PgUp / PgDn read it."),
                new Row("Y / N", "Trade the marked goods / cancel."),
                Heading("Order parts where offered"),
                new Row("P", "Preview parts for a plan."),
                new Row("Left / Right", "Choose missing parts / full set."),
                new Row("Tab", "Switch plan side if available."),
                new Row("Enter", "Edit the order. Esc backs out."),
                Heading("Shelter site preview"),
                new Row("Arrows", "Shift the plan."),
                new Row("Enter", "Rotate the door."),
                new Row("Tab", "Flip the layout."),
                new Row("T", "Trace. Enter saves the trace."),
                new Row("Esc", "Cancel a trace or close the preview."),
            },
            new Row[]
            {
                Heading("Quests, travel and records"),
                Heading("Q opens the journal"),
                new Row("Tab", "Cycle Quests, Notes and Learn."),
                new Row("L", "Open Learn. Up / Down pick a lesson."),
                new Row("Enter", "Follow or stop following a lesson."),
                new Row("Left / Right", "Page quests or notes. Page keys too."),
                new Row("R", "Renounce lost quests on Quests."),
                new Row("Q / Esc", "Return to play."),
                Heading("Travel"),
                new Row("<  Shift+,", "Go up. Surface opens the world map."),
                new Row("!", "Find a settlement. Move onto it."),
                new Row(">  Shift+.", "Go down or enter selected place."),
                Note("If you walk to stairs, any key stops the walk."),
                new Row("F4", "Open route journal or read receipts."),
                Note("Start recording, walk, then reopen to mark,"),
                Note("review, discard or finish and name your route."),
                Heading("People"),
                new Row("T", "Toggle Thoughts while playing."),
                new Row("F", "Open faction standings. Esc closes."),
                Note("Browse with Up / Down or K / J."),
            },
            new Row[]
            {
                Heading("Messages, menus and saves"),
                Heading("In the world or Look"),
                new Row("= or -", "Scroll older or newer messages."),
                new Row("F2", "History. Tab swaps World / Combat."),
                new Row("Left / Up", "Older. Right / Down advance."),
                new Row("PgUp / PgDn", "Page. Home oldest, End latest."),
                new Row("Esc", "Return to play or the Look cursor."),
                Heading("Readers"),
                new Row("Left / Right", "Page back / forward. Page keys too."),
                new Row("Enter / Space", "Advance. Close on the last page."),
                new Row("Tab", "Switch overview / details if shown."),
                new Row("Esc", "Back to overview or prior screen."),
                Heading("Pause and checkpoints"),
                new Row("Tab / Esc", "Pause. Up / Down then Enter chooses."),
                new Row("Left / Right", "Adjust graphics or audio settings."),
                new Row("Esc", "Back one level. Tab closes Pause."),
                new Row("F5", "Quick save the current game."),
                new Row("F6", "Quick load. Unsaved progress is lost."),
                Note("Save before Quit if you want to keep progress."),
                Note("Help opened from Pause returns there."),
            },
            new Row[]
            {
                Heading("Starting and display"),
                Heading("Before play"),
                new Row("C / N", "Continue a save / start a new game."),
                new Row("Up / Down", "Browse builds. W / S also work."),
                new Row("1 to 9", "Highlight that build if listed."),
                new Row("Enter / Space", "Begin with the highlighted build."),
                new Row("L / R", "At death, load if saved / restart."),
                Heading("Display and progress"),
                new Row("Page Up / Down", "Zoom in / out. Mac Fn+Up / Down."),
                new Row("F3", "Read momentum and permanent levels."),
                new Row("F10", "Open or close spell effects settings."),
                Note("Up / Down select. Left / Right adjust. Enter"),
                Note("or Space changes mode or accepts Done. Esc exits."),
                new Row("F11", "Switch flat pixels / previous view."),
                new Row("Shift+F11", "Toggle previous 3D detail level."),
                new Row("Backslash", "Toggle previous view's sprites."),
                new Row("Backquote", "Toggle CRT overlay if available."),
                Heading("Debug shortcut in normal play"),
                new Row("F12", "Toggle invincibility until load."),
            },
            new Row[]
            {
                Heading("Mouse controls"),
                Heading("Point and click in the world"),
                new Row("Look", "Point at a tile. Click for actions."),
                new Row("Hotbar", "Click a slot to use its ability."),
                new Row("Aim", "Point then click to confirm throws,"),
                Note("vaults or placement. Click throw modes to switch."),
                new Row("Pour", "Right click to toggle one or all."),
                Heading("Menus"),
                new Row("Actions", "Hover to highlight. Click to choose."),
                Note("Pick options then Confirm. Click outside to exit."),
                new Row("Build / Pause", "Click to begin or select a menu row."),
                new Row("Talk / loot", "Click a reply, item or container."),
                new Row("Trade", "Add or review. Minus removes one."),
                new Row("Pack", "Click tabs, items, gear or commands."),
                new Row("Abilities", "Pick a row then click Activate."),
                new Row("Skills", "Click to select, review or assign."),
                new Row("Journal", "Pick a lesson then click its button."),
                new Row("Readers", "Click page buttons. Back returns."),
                new Row("Effects", "Drag sliders to adjust them."),
                new Row("Wheel", "Scroll lists, including reply rows."),
            },
        };

        private static readonly Row[][] Controller =
        {
            new Row[]
            {
                Heading("Controls  /  Controller"),
                Heading("Move and interact"),
                new Row("Left stick", "Select a direction for free (LS)."),
                new Row("RT", "Step that way, including diagonally."),
                Note("Neutral stick waits one turn. Hold RT to repeat."),
                Note("Release after danger stops you."),
                new Row("A", "Use that tile. Center the stick"),
                Note("for a contextual action here or nearby."),
                new Row("LT + A", "Use that tile. Center the stick"),
                Note("to pick from nearby targets."),
                new Row("Right stick", "Enter Look. Aim with either stick"),
                Note("or D-pad, then A or RT for actions. B returns."),
                Note("X recenters in Look. Y switches surfaces."),
                Heading("Menus"),
                new Row("Menu", "Character, inventory and journals."),
                new Row("View", "Pause for save, load, settings, quit."),
                new Row("LT + Menu", "Controls. LB / RB page this guide."),
                new Row("D-pad / stick", "Navigate. A confirms. B goes back."),
                Note("View backs out. In chat X only reveals text."),
                Note("Release held controls after changing screens."),
            },
            new Row[]
            {
                Heading("Controller movement and combat"),
                Heading("In the world"),
                new Row("LB", "Attack the indicated adjacent enemy."),
                Note("Center the stick for the nearest enemy in reach."),
                new Row("LT + LB", "Force attack. Can anger a neutral."),
                new Row("LT + RB", "Pick a carried item to throw."),
                new Row("B", "Recover at a nearby bed or campfire"),
                Note("when injured. Choose a service. Costs may apply."),
                new Row("LT + B", "Wait 1, 10 or 100 turns or rest."),
                Note("Waiting does not heal. Danger stops long waits."),
                new Row("Y", "Walk toward a local edge."),
                Note("For a direction prompt, point the left stick"),
                Note("then press A or RT. B cancels."),
                new Row("LT + Y", "Explore locally. No automatic loot."),
                new Row("Press LS", "List visible points of interest."),
                Note("Travel stops on input or danger."),
                Note("You stay in this zone."),
                new Row("D-pad up/down", "Stairs or map. Release between uses."),
                new Row("LT + D-pad left/right", "Zoom in / out."),
                new Row("LT + RT", "Highlight visible points of interest."),
            },
            new Row[]
            {
                Heading("Controller menus and abilities"),
                new Row("D-pad left/right", "Select ability. X uses it."),
                new Row("LT + X", "Open all abilities. Y opens slots."),
                Note("Choose a slot or Clear, then A. B cancels."),
                new Row("LT + D-pad up/down", "One page of ten slots only."),
                new Row("Y / Menu", "Tab in menus. Y takes all in pickup."),
                new Row("X", "Pack commands, pickup secondary,"),
                Note("order parts or offer a deal where available."),
                new Row("LB / RB", "Left / right. In Skills, disciplines."),
                new Row("Right stick", "Up / down pages readers."),
                new Row("LT + RT", "Item details where supported."),
                Note("In Skills, X assigns. When aiming, Y switches"),
                Note("body / ground or amount. LB toggles throw focus."),
                Note("A / RT confirm a target. B cancels."),
                new Row("A / X", "Continue / new game. At death,"),
                Note("load / restart. Browse builds then A to begin."),
                Heading("Reserved controls"),
                Note("RB fire, right stick click reload and LT + right"),
                Note("stick click replace cell are unavailable."),
                Note("Use the keyboard for keyboard-only commands."),
            },
            new Row[]
            {
                Heading("Controller  /  Trade"),
                new Row("Y", "Switch sides at the counter."),
                new Row("Press RS", "Read trade receipts."),
                new Row("LT + RT", "Examine the selected item."),
                new Row("LT + Y", "Switch shop / deal at dram traders."),
                Note("Returning to the shop clears the offer."),
                Heading("Buy or sell directly"),
                new Row("A", "Review a purchase or sale."),
                new Row("Left / Right", "Change quantity. LT + A selects all."),
                new Row("X", "Pick an affordable amount if shown."),
                Heading("Trade goods for goods"),
                new Row("A / Left", "Add one / remove one."),
                new Row("LT + A", "Mark or clear the whole stack."),
                new Row("LT + X", "Balance the offer with salt."),
                new Row("X", "Review the offer. B edits it."),
                Note("Check the quantities before confirming with A."),
                Heading("Quests and field notes"),
                new Row("Menu", "Character, then Quest log."),
                new Row("Y", "Change tabs. LB / RB turn pages."),
                new Row("LT + X", "Renounce lost work on Quests."),
            },
        };

        internal static IEnumerable<Row[]> Pages(bool controllerFirst)
        {
            foreach (var page in controllerFirst ? Controller : Keyboard) yield return page;
            foreach (var page in controllerFirst ? Keyboard : Controller) yield return page;
        }

        private static Row[] CollectBindings()
        {
            var rows = new List<Row>();
            foreach (var page in Pages(false))
                foreach (var row in page)
                    if (!string.IsNullOrEmpty(row.Key)) rows.Add(row);
            return rows.ToArray();
        }

        public static readonly Row[] Bindings = CollectBindings();

        /// <summary>Plain-text counterpart of the paged reference. Never writes the log.</summary>
        public static string BuildReaderText()
        {
            var lines = new List<string>();
            PrintHelp(lines.Add);
            return string.Join("\n", lines);
        }

        public static void PrintHelp(Action<string> log)
        {
            if (log == null) return;
            foreach (var page in Pages(false))
                foreach (var row in page)
                    log(string.IsNullOrEmpty(row.Key) ? row.What : row.Key + " — " + row.What);
        }

        public static void PrintBootSummary(Action<string> log)
        {
            if (log == null) return;
            if (NativeGamepadInput.IsConnected)
                log("Controller: LS direction, RT step/wait, A use, X ability, Menu character, View pause, LT + Menu controls.");
            log("WASD/arrows move. Bump to attack. I inventory, G pick up, X skills, M abilities, F5 save.");
            log("Surface: < (Shift+,) world map. Find a ! settlement. > (Shift+.) enters the selected destination.");
            log("Villagers have work for you. Q opens your quest log. Then L opens Learn.");
            log("F1 Controls. C then direction for actions, or L for Look, then arrows, then Enter. Same nearby actions.");
        }
    }
}
