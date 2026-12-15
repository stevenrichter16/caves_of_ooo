using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// The scraper (Docs/MACHINE-INVENTED-USES.md 3u): a flat iron blade for taking scale, crust and rime from where a place gives it off, by hand and at once. It is the settling tray's quick cousin. Beside a source (the
    /// same <see cref="ProofingSources"/> rule: a steam vent or ash bed, a frost vent or ice sheet, a pool of brine, acid or mire) it takes <b>one</b> level-one reagent of that source's element from the source's own shared
    /// stock (<see cref="SourceStockPart"/>, the supply every settling tray at that source draws on), so a scraper and a tray at one source share one finite supply and neither adds to it. Where the tray waits and is quiet,
    /// the scraper is immediate and loud: every scrape rings through the stone (<see cref="Noise.Mark"/>), which is how eyeless sound-hunters find you. Because the frost vents and ice sheets are underground, it is also how
    /// a player carries cold out of the deep, where a camp kit cannot be set. Nothing is spent but the time and the noise; the catch is unsellable like every free reagent.
    /// <para>It is used where the source is: press C beside the vent, pool or ice and the source's own menu offers "scrape ..." (<see cref="AddCellRows"/>), run by the scraper in the pack, so the pack is never opened. The row names
    /// the exact source it was drawn for. The pack offers the nearest visible, reachable face of each distinct deposit within two cells.</para>
    /// </summary>
    public sealed class ScraperPart : Part, IDescribeUse, IInventoryActionReceiptOwner
    {
        public override string Name => "Scraper";
        public const string Command = "ScrapeSource";

        /// <summary>The world-menu form of the command: this prefix followed by the exact source's escaped ID.</summary>
        public const string CellPrefix = Command + "|";
        const string PackPrefix = "ScrapePack|";
        const string SkimPrefix = "SkimSource|";
        const string ShavePrefix = "ShaveRime|";
        enum SourceWork { Scrape, Skim, Shave }

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<ScraperPart>() == this
            && (command == Command || command?.StartsWith(CellPrefix, StringComparison.Ordinal) == true
                || command?.StartsWith(PackPrefix, StringComparison.Ordinal) == true);

        internal static bool IsBladeCommand(string command) => command?.StartsWith(SkimPrefix, StringComparison.Ordinal) == true
            || command?.StartsWith(ShavePrefix, StringComparison.Ordinal) == true;

        internal static void AddBladeRows(Entity tool, GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone");
            var cell = e.GetParameter<Cell>("Cell");
            var actions = e.GetParameter<InventoryActionList>("Actions");
            if (actions == null || !RouteWorkMenu.Visible(cell) || !CanAct(actor, zone)
                || !MaterialCuttingWorkReceipt.Usable(actor, tool, zone)) return;
            foreach (var source in cell.Objects)
            {
                var rime = RimeElement(source);
                bool shave = rime != null;
                if (shave ? !BesideRime(actor, zone, source) : !BesidePool(actor, zone, source)) continue;
                var kind = rime ?? PoolElement(source);
                if (kind == null) continue;
                var holder = ProofingSources.StockHolder(zone, source, kind);
                var stock = holder.GetPart<SourceStockPart>();
                string name = shave ? "ShaveRime" : "SkimSource";
                string label = (shave ? "shave " : "skim ") + SettlingTrayPart.ReagentName(kind) + " from the " + source.GetDisplayName();
                string command = Quote(shave ? ShavePrefix : SkimPrefix, zone, source);
                if (stock == null || stock.AvailableAt(WorldClock.CurrentTick) > 0)
                    actions.AddActionWithHint(name, label, command,
                        shave ? "One action for one rime flake from the same deposit a scraper uses. Keeps your blade and makes noise."
                            : "One action for one crust from the shared deposit. Leaves the liquid and makes noise.",
                        '\0', 20, false, ActionTime.OneAction);
                else
                    actions.AddDisabled(name, label, "spent", SpentReason(source), '\0', 20);
            }
        }

        internal static bool WorkWithBlade(Entity tool, GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            var selected = e.GetStringParameter("Command").Split('|');
            if (selected.Length != 5 || zone == null || WorldResourceActions.Decode(selected[2]) != zone.ZoneID || !int.TryParse(selected[3], out int x)
                || !int.TryParse(selected[4], out int y) || zone.GetCell(x, y) is not { } cell)
                return false;
            var work = selected[0] == "ShaveRime" ? SourceWork.Shave : SourceWork.Skim;
            return Scrape(tool, actor, zone, e.GetParameter<InventoryTransaction>("InventoryTransaction"), selected[1], 1, cell, work);
        }

        internal static ProofingElement RimeElement(Entity source)
        {
            if (source == null || !source.HasTag("Terrain") || source.HasPart<FuelPart>()
                || source.GetPart<PhysicsPart>() is not { Takeable: false } physics || physics.ParentEntity != source
                || source.GetPart<TileStateSourcePart>() is not { Cold: > 0, Heat: <= 0 } cold || cold.ParentEntity != source
                || source.Parts.Count(part => part is TileStateSourcePart) != 1
                || source.GetPart<RenderPart>() is not { Visible: true } render || render.ParentEntity != source)
                return null;
            return ProofingSources.ElementOf(source) is { SourceTile: "cold" } kind ? kind : null;
        }

        static ProofingElement SourceElement(Entity source, SourceWork work) => work switch
        {
            SourceWork.Skim => PoolElement(source),
            SourceWork.Shave => RimeElement(source),
            _ => ProofingSources.ElementOf(source)
        };

        static string WorkVerb(SourceWork work) => work switch
        {
            SourceWork.Skim => "skim",
            SourceWork.Shave => "shave",
            _ => "scrape"
        };

        static ProofingElement PoolElement(Entity source)
        {
            var kind = ProofingSources.ElementOf(source);
            return kind != null && string.IsNullOrEmpty(kind.SourceTile) && source.HasTag("Terrain")
                && source.GetPart<PhysicsPart>() is { Takeable: false }
                && source.GetPart<RenderPart>() is { Visible: true }
                && source.Parts.Count(part => part is LiquidPoolPart) == 1 ? kind : null;
        }

        static bool BesidePool(Entity actor, Zone zone, Entity source)
            => WorldResourceActions.Ground(source, zone) && RouteWorkMenu.Visible(zone.GetEntityCell(source))
                && SpatialQuery.Distance(zone, actor, source) == 1;

        static bool BesideRime(Entity actor, Zone zone, Entity source) => SpatialQuery.Distance(zone, actor, source) == 1
            && CanReachSource(zone, zone.GetEntityCell(actor), source, 1);

        const string Hint = "Takes one grain at once from the place's own supply, the one a settling tray at the same place draws on. It rings through the stone: eyeless hunters will hear it.";

        public int Order => 30;

        /// <summary>How to use it, what it needs and what it costs, from the live constants (the owner, 2026-11-21); the "right now" line is built from <see cref="AddRow"/>'s own row.</summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            guide.How.Add("Choose a deposit from the scraper in your pack. Up close, choose Scrape in the source's C menu.");
            guide.Needs.Add("a visible steam vent, ash bed, frost vent, ice sheet or pool of brine, acid or mire. Stay within one step for C or within " + ProofingSources.Reach + " cells for the pack");
            guide.Limits.Add("Each scrape takes one grain and makes noise that eyeless hunters can hear.");
            guide.Notes.Add("The pack lists each deposit within " + ProofingSources.Reach + " cells with a clear path. Connected patches that give the same material share one entry.");
            guide.Notes.Add("A source holds " + SourceStockPart.MinCapacity + " to " + SourceStockPart.MaxCapacity
                + " grains and recovers one each day. A settling tray draws on the same supply. What you scrape cannot be sold.");
            var actor = context.Viewer; if (actor == null) return;
            guide.WhyNot = !UseGuides.CarriedBy(actor, ParentEntity) ? UseGuides.PickUpFirst : actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true ? "you cannot act just now"
                : "no steam vent, ash bed, frost vent, ice sheet or pool of brine, acid or mire is within " + ProofingSources.Reach + " cells that you can see and reach";
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions") { AddRow(e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone") ?? e.GetParameter<Entity>("Actor")?.SpatialZone, e.GetParameter<InventoryActionList>("Actions")); return true; }
            if (e.ID == WorldInteractionSystem.WorldCellActionsEvent) { AddCellRows(e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone"), e.GetParameter<Cell>("Cell"), e.GetParameter<InventoryActionList>("Actions")); return true; }
            if (e.ID == "InventoryAction")
            {
                var actor = e.GetParameter<Entity>("Actor"); var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
                if (Parse(e.GetStringParameter("Command"), zone, out string sourceId, out int reach, out Cell selectedCell)
                    && Scrape(ParentEntity, actor, zone, e.GetParameter<InventoryTransaction>("InventoryTransaction"), sourceId, reach, selectedCell))
                { e.Handled = true; return false; }
            }
            return true;
        }

        static string Quote(string prefix, Zone zone, Entity source)
        {
            var cell = zone.GetEntityCell(source);
            return prefix + Uri.EscapeDataString(source.ID) + "|" + Uri.EscapeDataString(zone.ZoneID) + "|" + cell.X + "|" + cell.Y;
        }

        static bool Parse(string command, Zone zone, out string sourceId, out int reach, out Cell selectedCell)
        {
            sourceId = null; reach = ProofingSources.Reach; selectedCell = null;
            if (command == Command) return true; // Legacy caller without a stored selection.
            if (command == null) return false;
            bool interact = command.StartsWith(CellPrefix, StringComparison.Ordinal);
            if (!interact && !command.StartsWith(PackPrefix, StringComparison.Ordinal)) return false;
            var fields = command.Split('|');
            if (interact)
            {
                reach = 1;
                if (fields.Length == 2)
                {
                    sourceId = fields[1];
                    return true; // Older exact-ID interaction.
                }
            }
            if (fields.Length != 5 || zone == null || WorldResourceActions.Decode(fields[2]) != zone.ZoneID
                || !int.TryParse(fields[3], out int x) || !int.TryParse(fields[4], out int y)) return false;
            sourceId = fields[1];
            selectedCell = zone.GetCell(x, y);
            return selectedCell != null;
        }

        static bool CanAct(Entity actor, Zone zone) => WorldResourceActions.ActorCurrent(actor, zone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;

        static bool CanReachSource(Zone zone, Cell origin, Entity source, int reach)
        {
            if (origin == null || !WorldResourceActions.Ground(source, zone)
                || source.GetPart<RenderPart>() is not { Visible: true } render || render.ParentEntity != source) return false;
            var at = zone.GetEntityCell(source);
            return RouteWorkMenu.Visible(at) && Math.Max(Math.Abs(at.X - origin.X), Math.Abs(at.Y - origin.Y)) <= reach
                && AIHelpers.HasLineOfSight(zone, origin.X, origin.Y, at.X, at.Y);
        }

        static Entity FindPackSource(Zone zone, Cell origin, out ProofingElement kind)
            => ProofingSources.Find(zone, origin, out kind, e => CanReachSource(zone, origin, e, ProofingSources.Reach));

        bool Usable(Entity actor, Zone zone) => CanAct(actor, zone) && WorldResourceActions.Carried(actor, ParentEntity, single: true);

        static string Label(Entity face, ProofingElement kind)
            => "scrape " + SettlingTrayPart.ReagentName(kind) + " from the " + face.GetDisplayName();

        // Looking at an untouched source must not create or advance stock.
        static bool HasStock(Entity holder) => holder.GetPart<SourceStockPart>() is not { } stock
            || stock.AvailableAt(WorldClock.CurrentTick) > 0;

        static string SpentReason(Entity near)
            => "The shared catch at the " + near.GetDisplayName() + " is spent for now. It gives a little more each day.";

        static string Offset(Cell from, Cell to)
        {
            int x = to.X - from.X, y = to.Y - from.Y;
            if (x == 0 && y == 0) return "here";
            string vertical = y < 0 ? "N" : y > 0 ? "S" : "";
            string horizontal = x < 0 ? "W" : x > 0 ? "E" : "";
            int dx = Math.Abs(x), dy = Math.Abs(y);
            if (dx != 0 && dy != 0 && dx != dy) return dy + vertical + " " + dx + horizontal;
            int distance = Math.Max(dx, dy);
            return (distance > 1 ? distance.ToString() : "") + vertical + horizontal;
        }

        void AddRow(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !Usable(actor, zone)) return;
            var origin = zone.GetEntityCell(actor);
            if (origin == null) return;
            var faces = new List<(Entity source, ProofingElement kind, int distance)>();
            const int reach = ProofingSources.Reach;
            for (int y = origin.Y - reach; y <= origin.Y + reach; ++y)
                for (int x = origin.X - reach; x <= origin.X + reach; ++x)
                {
                    var cell = zone.GetCell(x, y);
                    if (cell == null || !RouteWorkMenu.Visible(cell)) continue;
                    foreach (var source in cell.Objects)
                    {
                        var kind = ProofingSources.ElementOf(source);
                        if (kind != null && CanReachSource(zone, origin, source, reach))
                            faces.Add((source, kind, Math.Max(Math.Abs(x - origin.X), Math.Abs(y - origin.Y))));
                    }
                }
            if (faces.Count == 0) return;
            faces.Sort((a, b) => a.distance != b.distance ? a.distance.CompareTo(b.distance)
                : string.CompareOrdinal(a.source.ID, b.source.ID));
            var covered = new HashSet<Entity>();
            var deposits = new List<(Entity face, ProofingElement kind, bool ready)>();
            foreach (var (face, kind, _) in faces)
            {
                if (covered.Contains(face)) continue;
                var holder = ProofingSources.StockHolder(zone, face, kind, covered);
                deposits.Add((face, kind, HasStock(holder)));
            }

            char key = 's';
            foreach (var (face, kind, ready) in deposits)
            {
                string label = Label(face, kind);
                if (deposits.Count > 1) label += " (" + Offset(origin, zone.GetEntityCell(face)) + ")";
                if (!ready)
                    actions.AddDisabled(Command, label, "spent", SpentReason(face), '\0', 19);
                else
                {
                    actions.AddActionWithHint(Command, label, Quote(PackPrefix, zone, face), Hint, key, 20, false, ActionTime.OneAction);
                    key = '\0';
                }
            }
        }

        /// <summary>
        /// The scrape rows of one cell's interact (C) menu, offered when the world-cell event asks this scraper about a cell (<see cref="WorldInteractionSystem.AppendToolActions"/> fires it on every carried item, runs the row through
        /// the scraper and fills in the rest): for each source in the cell that is beside you (or under you), one row that names that exact source, so the pack is never opened. A source with nothing left is a disabled row that says so.
        /// Nothing is added for a scraper that cannot be used now (not carried, the actor blocked or not current), for a cell more than one step away, or for what is not a source (a pool a flask made, one drawn dry, a creature).
        /// </summary>
        void AddCellRows(Entity actor, Zone zone, Cell cell, InventoryActionList actions)
        {
            if (actions == null || cell == null || !Usable(actor, zone)) return;
            var origin = zone.GetEntityCell(actor);
            foreach (var e in cell.Objects.ToArray())
            {
                var kind = ProofingSources.ElementOf(e); if (kind == null || !CanReachSource(zone, origin, e, 1)) continue;
                string label = Label(e, kind);
                if (HasStock(ProofingSources.StockHolder(zone, e, kind))) actions.AddActionWithHint("ScrapeSource", label, Quote(CellPrefix, zone, e), Hint, '\0', 20, false, ActionTime.OneAction);
                else actions.AddDisabled("ScrapeSource", label, "spent", SpentReason(e), '\0', 20);
            }
        }

        /// <summary>Draw one grain from the quoted source, or use the nearest reachable source for the legacy unquoted command.</summary>
        static bool Scrape(Entity tool, Entity actor, Zone zone, InventoryTransaction tx, string sourceId, int reach,
            Cell selectedCell = null, SourceWork work = SourceWork.Scrape)
        {
            var pack = actor?.GetPart<InventoryPart>();
            bool usesBlade = work != SourceWork.Scrape;
            if (!CanAct(actor, zone) || pack == null || !usesBlade && !WorldResourceActions.Carried(actor, tool))
                return Block(tool, actor, "invalid-context", "You cannot scrape anything now.");
            var origin = zone.GetEntityCell(actor);
            int now = WorldClock.CurrentTick; Entity near; ProofingElement kind;
            if (sourceId == null)
            {
                near = FindPackSource(zone, origin, out kind);
            }
            else
            {
                near = WorldResourceActions.ExactGround(zone, sourceId);
                kind = SourceElement(near, work);
            }
            if (near == null || kind == null) return Block(tool, actor, "no-source",
                sourceId == null ? "There is nothing here to scrape." : "There is nothing there to scrape.");
            bool ReachCurrent() => (selectedCell == null || zone.GetEntityCell(near) == selectedCell)
                && (work switch
                {
                    SourceWork.Skim => BesidePool(actor, zone, near),
                    SourceWork.Shave => BesideRime(actor, zone, near),
                    _ => CanReachSource(zone, origin, near, reach)
                });
            if (!ReachCurrent()) return Block(tool, actor, "out-of-reach", "That source is no longer within reach.");

            var blade = usesBlade ? MaterialCuttingWorkReceipt.ForTool(actor, near, tool, zone) : null;
            if (usesBlade && blade == null) return Block(tool, actor, "invalid-tool", "You need a sound blade to " + WorkVerb(work) + ".");
            var holder = ProofingSources.StockHolder(zone, near, kind);
            var sourceCell = zone.GetEntityCell(near);
            var priorStock = holder.GetPart<SourceStockPart>();
            bool ContextCurrent() => CanAct(actor, zone) && actor.GetPart<InventoryPart>() == pack
                && zone.GetEntityCell(actor) == origin && zone.GetEntityCell(near) == sourceCell && ReachCurrent()
                && (sourceId == null || WorldResourceActions.ExactGround(zone, sourceId) == near)
                && (usesBlade ? blade.Current() : WorldResourceActions.Carried(actor, tool)) && SourceElement(near, work) == kind
                && ProofingSources.StockHolder(zone, near, kind) == holder;
            bool own = tx == null; tx ??= new InventoryTransaction();
            try
            {
                if (!tx.TryClaim(actor, actor, Command) || !tx.TryClaim(holder, actor, Command)
                    || (usesBlade ? !blade.Begin(tx, Command) || !tx.TryClaim(near, actor, Command) : !tx.TryClaim(tool, actor, Command)))
                    return Block(tool, actor, "in-progress", "That is already being worked.");
                if (priorStock?.AvailableAt(now) <= 0) return Block(tool, actor, "spent", SpentReason(near));
                var reagent = HarvestablePart.Factory?.CreateEntity(kind.Collects);
                if (reagent == null) return Block(tool, actor, "no-reagent", "The place gives you nothing you can take.");
                bool OriginalCrust(Entity item) => item?.BlueprintName == kind.Collects && item.HasTag("NoTrade")
                    && item.GetPart<ReagentPart>() is { } reagentPart && reagentPart.ParentEntity == item;
                if (!OriginalCrust(reagent))
                    return Block(tool, actor, "no-reagent", "The source gives you nothing you can take.");
                if (!ContextCurrent() || holder.GetPart<SourceStockPart>() != priorStock)
                    return Block(tool, actor, "changed-source", "The source changed before you could scrape it.");
                if (priorStock?.AvailableAt(now) <= 0) return Block(tool, actor, "spent", SpentReason(near));
                var stock = SourceStockPart.For(zone, holder, now);
                int available = stock.Available, last = stock.LastTick;
                stock.Reconcile(now);
                int paid = --stock.Available, paidTick = stock.LastTick;
                InventoryUnitOutputReceipt output = null;
                tx.Do(null, () =>
                {
                    if (holder.GetPart<SourceStockPart>() != stock || output is { RetractedUnit: false }) return;
                    if (stock.Available == paid && stock.LastTick == paidTick)
                    {
                        if (priorStock == null) holder.RemovePart(stock);
                        else { stock.Available = available; stock.LastTick = last; }
                    }
                    else stock.Available = WaterQuantityUndo.Restore(stock.Available, -1, stock.Capacity);
                });
                if (!InventoryUnitOutputReceipt.TryPlace(pack, actor, reagent, tx, Command, out output))
                    return Block(tool, actor, "no-room", "You cannot carry any more.");
                tx.BeforeCommit(() => WorldClock.CurrentTick == now && ContextCurrent()
                    && holder.GetPart<SourceStockPart>() == stock && stock.Available == paid && stock.LastTick == paidTick
                    && output.Current() && OriginalCrust(output.Recipient));
                string label = SettlingTrayPart.ReagentName(kind), source = near.GetDisplayName(); string element = kind.Id;
                tx.AfterCommit(() =>
                {
                    SettlingTrayPart.InvalidateVisibleTrays(zone);
                    Noise.Mark(actor);   // the strike is heard, whatever follows
                    MessageLog.Add("You " + WorkVerb(work) + " " + label + " from the " + source + ". It rings.");
                    Diag.Record("furniture", "SourceScraped", actor, near, new { element, left = stock.Available });
                });
                if (own) tx.Commit();
                return true;
            }
            finally { if (own) tx.Rollback(); }
        }

        static bool Block(Entity tool, Entity actor, string code, string message)
        {
            MessageLog.Add(message);
            Diag.Record("furniture", "ScraperRefused", actor: actor, target: tool, payload: new { code });
            return false;
        }
    }
}
