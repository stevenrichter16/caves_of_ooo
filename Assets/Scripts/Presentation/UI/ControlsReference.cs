using System;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// ALPHA-READINESS item 5 — the single DISPLAY table of key
    /// bindings, feeding the F1/'?' help dump, the boot summary, and
    /// the pause menu's Controls entry. Display-only by design: input
    /// dispatch still lives in InputHandler's hard-coded checks (a
    /// rebind UI would need a dispatch refactor — out of alpha scope,
    /// noted by the plan verifier). When a binding changes, update it
    /// HERE and in the dispatch site; AlphaOnboardingTests pins the
    /// core rows so the table cannot silently rot to empty.
    /// </summary>
    public static class ControlsReference
    {
        public struct Row
        {
            public string Key;
            public string What;
            public Row(string key, string what) { Key = key; What = what; }
        }

        private const string ChartOutlines = "The cyan outline marks your cell. The yellow outline marks the cell you are inspecting. When you inspect your own cell, yellow sits inside cyan.";
        private const string MapLegend = "The regional chart shows the surface chunks and towns in your current region. Open the whole overworld to see terrain and towns across a regional border. Brighter ground traces the terrain you have explored. The darker hatching is uncharted. Each chunk shows up to three terrain marks. Waves mark a river, reeds wetland, a pine woodland, furrows fields, twin tracks a road, and stepping stones a ford. Look lists all major terrain, even when a mark has no room. A few trees or crop rows can grow outside a woodland or field. Each kind of mark has a fixed slot in every cell. A wave in the upper right means the chunk contains a river. Its banks may lie anywhere in the chunk. Find the banks, paths and rows on foot.";
        private const string WalkMap = "Cyan = you. Arrows move.\n[Shift+T] Find town\n[Shift+period] Enter your cell\n";
        private const string MarkSlots = "Marks have fixed slots by type.\nTerrain can lie anywhere here.";
        private const string ReadMap = "Up to 3 marks. [L] All terrain\n" + MarkSlots;
        private const string CursorKey = "Cyan = you   Yellow = cursor";
        private const string CursorMap = CursorKey + "\n[Arrows] Inspect   [Esc] Travel\n[F1] Help   [Shift+T] Find town\n";
        private const string GroundKey = "Bright=on foot  Hatch=uncharted";
        private const string RoofMap = GroundKey + "\nRoof = village    [V] Compact\n[Shift+V] World terrain & towns";
        private const string WorldTerrainMap = GroundKey + "\nWorld terrain / roof = village\n[V] Compact   [Shift+V] Region";
        private const string CompactMap = "! = village     [V] Region\n[Shift+V] World terrain";

        internal static string ChartHint(bool looking, WorldChartView chart, bool controller, bool surveyed)
        {
            bool compact = chart == WorldChartView.CompactOverworld;
            bool worldwide = chart == WorldChartView.DetailedOverworld;
            if (controller)
            {
                const string padLook = CursorKey + "\n[Stick] Inspect   [B] Travel\n[LS click] Find town";
                if (looking)
                {
                    if (compact) return padLook;
                    return surveyed ? padLook + "\n" + GroundKey + "\n" + MarkSlots : padLook + "\n" + GroundKey;
                }
                const string padWalk = "Cyan = you. LS + RT move. D-pad down enters your cell.\n[LS click] Find town\n";
                if (compact) return padWalk + "! = village. Right stick: Look.\nLT + D-pad left: world terrain.";
                const string padRead = "Up to 3 marks. Right stick: Look for all terrain.\n" + MarkSlots;
                const string padWorld = padWalk + GroundKey + "\nWorld terrain. Roof = village.\nLT + D-pad: left for region, right for compact.";
                const string padRegion = padWalk + GroundKey + "\nRoof = village. LT + D-pad right: world terrain and towns.";
                if (worldwide) return surveyed ? padWorld + "\n" + padRead : padWorld;
                return surveyed ? padRegion + "\n" + padRead : padRegion + "\nRight stick: Look.";
            }
            if (looking)
            {
                if (compact) return CursorMap + CompactMap;
                if (worldwide) return surveyed ? CursorMap + WorldTerrainMap + "\n" + MarkSlots : CursorMap + WorldTerrainMap;
                return surveyed ? CursorMap + RoofMap + "\n" + MarkSlots : CursorMap + RoofMap;
            }
            if (compact) return WalkMap + CompactMap + "\n[L] Inspect a cell";
            if (worldwide) return surveyed ? WalkMap + WorldTerrainMap + "\n" + ReadMap : WalkMap + WorldTerrainMap + "\n[L] Inspect a cell";
            return surveyed ? WalkMap + RoofMap + "\n" + ReadMap : WalkMap + RoofMap + "\n[L] Inspect a cell";
        }

        public static readonly Row[] Bindings =
        {
            new Row("WASD / arrows / numpad", "move (bump a hostile to attack)"),
            new Row(". / numpad-5", "wait a turn"),
            new Row("I", "inventory (equip, use, drop, throw)"),
            new Row("C", "interact / talk (pick a direction)"),
            new Row("G / ,", "pick up what's underfoot"),
            new Row("L", "look mode: move the cursor, Enter for actions, Esc to return"),
            new Row("Tab (local Look)", "choose a person or creature in sight to inspect their cell"),
            new Row("Shift+T (world map)", "find a town by name and inspect its cell. Esc returns to travel"),
            new Row("V (world map)", "open the compact settlement overview, or return from it to your region"),
            new Row("Shift+V (world map)", "show towns and terrain across the whole overworld. Press Shift+V again for your region. L inspects a cell"),
            new Row("Page Up / Page Down", "world zoom in/out (Mac: Fn+Up/Down; flat pixels: 1x-4x)"),
            new Row("X", "skills (spend skill points)"),
            new Row("M", "ability manager (bind abilities to slots)"),
            new Row("1-0", "use hotbar ability"),
            new Row("Q", "quest log (Tab for Field Notes)"),
            new Row("F4", "route journal (record and review walks)"),
            new Row("Tab / Esc", "pause menu (save, load, controls, graphics, quit)"),
            new Row("F5", "quick save"),
            new Row("F6", "quick load"),
            new Row("F12", "toggle player invincibility (debug; resets on load)"),
            new Row("< / Shift+,", "use stairs up, or open the world map from the surface"),
            new Row("Shift+period (>)", "use stairs down, or enter the world-map cell under your traveler"),
            new Row("World map villages", "roof on the detailed chart, ! on the compact overview. Use L to read the village name"),
            new Row("F1 / ?", "this controls list"),
        };

        internal static string LookHelp(bool chart, bool surveyed)
        {
            const string cursor = "Look\n\nArrows or WASD move the inspection cursor. A period returns it to your traveler. Enter opens the actions at the inspected cell. Esc leaves Look.";
            if (!chart) return cursor + "\n\nTab lists the people and creatures you can see on screen. Choose one to look at their cell. Esc closes the list.";
            const string travel = "\n\n" + ChartOutlines + " Shift+T finds a town by name. Choosing it moves the inspection cursor. The region shows local towns. Press Shift+V to see towns and terrain in all regions. Press it again for your region. V opens the compact overworld (! for a village) and returns to your region. Detailed charts mark villages with a roof. Leave Look with Esc, move the traveler onto a cell, then press Shift+period (>) to enter that cell.";
            return surveyed ? cursor + travel + "\n\n" + MapLegend : cursor + travel;
        }

        /// <summary>Full optional reader; never logs or opens a UI on its own.</summary>
        public static string BuildReaderText()
        {
            var lines = new System.Collections.Generic.List<string> { "Controls", "" };
            lines.Add("Controller - world");
            lines.Add("Left stick: select a direction for free. RT: step (diagonals supported); neutral stick waits one turn. Held RT repeats until danger; release to rearm.");
            lines.Add("A: use the indicated cell, or a contextual action underfoot/nearby. LT + A: nearby interaction picker, or use the indicated cell.");
            lines.Add("B: recover at a nearby bed/campfire when injured; full health does nothing. LT + B: wait 1/10/100 turns, stopping for danger. Waiting does not heal.");
            lines.Add("D-pad left/right: select ability. X: use selected ability. LT + X: all abilities. LT + D-pad up/down: one page of ten slots; no other hotbar pages.");
            lines.Add("LB: attack nearest adjacent hostile. LT + LB: force attack in a chosen direction. LT + RB: pick a carried item to throw.");
            lines.Add("Y: walk toward a local edge. LT + Y: safe local exploration. Left stick click: visible local points of interest, or Find town on the world map. Travel stops for danger/input, stays in this zone and does not auto-loot.");
            lines.Add("Right stick: look. D-pad up/down: stairs/world map. LT + D-pad left/right: zoom in/out. LT + RT: highlight visible points of interest.");
            lines.Add("Menu: character (inventory, attributes, skills, abilities, quests, factions, route journal, controls). View: pause (save/load, graphics, quit). LT + Menu: controls.");
            lines.Add("RB / right stick click / LT + right stick click: reserved fire / reload / replace cell. Missile weapons, reload and energy cells are unavailable in this build.");
            lines.Add("Controller - menus and targeting");
            lines.Add("D-pad/left stick: navigate menus. A: confirm. B: back. Y: tab; LB/RB: pages where supported. Right stick up/down: page readers. LT + RT: item details where supported.");
            lines.Add("Abilities screen: select an ability, then Y opens its hotbar-slot chooser. Choose a slot and press A to assign, or B to cancel.");
            lines.Add("Targeting: sticks/D-pad select a cell; A or RT confirms, B cancels. Release held controls after changing screens; release stair directions between actions.");
            lines.Add("At save/death prompts: A continue/load; X new game/restart. At character selection: D-pad browse, A begin.");
            lines.Add("");
            foreach (var row in Bindings) lines.Add(row.Key + " - " + row.What);
            lines.Add("\n" + ChartOutlines + " " + MapLegend);
            lines.Add("\nInside inventory: / search names; F1 selected item/craft details; F2 current effects. Escape first exits search.");
            lines.Add("Inside loot and trade: F1 selected item details. Reading is free; Escape returns to the same selection.");
            lines.Add("Skills and abilities: D full details. Ability manager: P optional rite preview, then direction when requested.");
            return string.Join("\n", lines);
        }

        /// <summary>Dump the full table, one line per binding.</summary>
        public static void PrintHelp(Action<string> log)
        {
            if (log == null) return;
            log("── Controls ──");
            for (int i = 0; i < Bindings.Length; i++)
                log($"{Bindings[i].Key} — {Bindings[i].What}");
            log(ChartOutlines + " " + MapLegend);
        }

        /// <summary>The glanceable first-boot text: core keys, the
        /// surface/map travel loop and the call-to-adventure.</summary>
        public static void PrintBootSummary(Action<string> log)
        {
            if (log == null) return;
            if (NativeGamepadInput.IsConnected)
                log("Controller: LS direction; RT step/wait; A use; X ability; Menu character; View pause; LT + Menu controls.");
            log("Move with WASD/arrows; bump enemies to attack. [I]nventory, [C] talk, [G]et, [L]ook.");
            log("[X] skills, [M] abilities, [F5] save, [F1] full controls.");
            log("Surface: [< / Shift+,] world map. [V] compact overworld. [Shift+V] towns and terrain in all regions. Villages: roof (compact: !). Move onto a destination, then press Shift+period (>) to enter your cell.");
            log("Ask villagers about work with [C]. [Q] records accepted quests. [Tab] there opens Field Notes.");
        }
    }
}
