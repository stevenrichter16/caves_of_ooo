using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// The settling tray (Docs/MACHINE-PROOFING.md, "the settling tray"): a shallow pan on a stand, set down within <see cref="ProofingSources.Reach"/> cells of a place that gives off one of the four elements (a steam
    /// vent or ash bed for heat, a frost vent or ice sheet for cold, a pool of brine for shock, a pool of acid or bog-mire for acid). While it stands it settles out, at most one level-one reagent of that
    /// element every <see cref="CatchTicks"/> and never more than <see cref="MaxHeld"/> at a time, drawing each from the source's own place-bound stock (<see cref="SourceStockPart"/>, shared by every tray at that
    /// source). It spends nothing and a spent source gives it nothing. One kit serves every element in the proofing table: it reads what the world declares, not names. A tray holding one element will not mix another
    /// into the same pan until it is emptied. Time is reconciled when it is read, emptied or taken up, never by a timer on a zone that is not loaded; reading it changes nothing.
    /// <para>A carried tray stops collecting. Its recorded contents can be gathered without setting it down again.</para>
    /// </summary>
    public sealed class SettlingTrayPart : Part, IDescribeState, IDescribeUse, IInventoryActionReceiptOwner
    {
        public override string Name => "SettlingTray";

        public const string Command = "GatherTray";
        const string UnpackPrefix = "UnpackTray|";
        static bool IsUnpack(string command) => command?.StartsWith(UnpackPrefix, StringComparison.Ordinal) == true;
        public bool OwnsInventoryReceipt(string command) => IsUnpack(command) && ParentEntity?.GetPart<SettlingTrayPart>() == this;
        public const int MaxHeld = 4, CatchTicks = WorldClock.DayLengthTicks / 2, SoonTicks = WorldClock.DayLengthTicks / 100;

        /// <summary>The element id of what the pan holds (empty when it holds nothing), how many it holds, the tick it was last brought up to date (-1 never), and the part of a catch period already elapsed.</summary>
        public string Element = "";
        public int Held, LastTick = -1, Progress;

        bool Standing(Zone zone) => zone != null && ParentEntity?.SpatialZone == zone && !PackableFixturePart.IsInertKit(ParentEntity);

        int CatchStart => Math.Max(LastTick, ParentEntity.GetPart<PackableFixturePart>()?.SetTick ?? -1);

        static bool InView(Zone zone, Entity owner) => WorldResourceActions.Ground(owner, zone)
            && owner.GetPart<RenderPart>() is { Visible: true } render && render.ParentEntity == owner
            && zone.GetEntityCell(owner) is { Explored: true, IsVisible: true };

        internal (string Glyph, string Color) Appearance(Zone zone)
        {
            var tray = ParentEntity;
            if (!Standing(zone) || tray.GetPart<SettlingTrayPart>() != this || !InView(zone, tray)) return default;
            if (Held > 0) return ("U", "&Y");

            int now = WorldClock.CurrentTick, from = CatchStart;
            if (from < 0 || now <= from || (long)Progress + now - from < CatchTicks) return default;
            var forecast = Project(zone, now);
            return forecast.Taken > 0 && InView(zone, forecast.Near) && InView(zone, forecast.Holder)
                ? ("u", "&Y") : default;
        }

        internal static void InvalidateVisibleTrays(Zone zone)
        {
            if (zone == null) return;
            foreach (var tray in zone.GetReadOnlyEntitiesWithPart<SettlingTrayPart>())
                if (tray.GetPart<SettlingTrayPart>()?.Standing(zone) == true && InView(zone, tray))
                    ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(tray), "Settling tray catch");
        }

        /// <summary>The pure projection of the tray at <paramref name="now"/>: what it would hold, how far into the next catch it would be, and the source it draws from. Changes nothing.</summary>
        readonly struct Projection
        {
            public readonly int Held, Progress, Taken, StockLeft, Capacity; public readonly bool Source, Mixed; public readonly Entity Near, Holder; public readonly ProofingElement Kind;
            public Projection(int held, int progress, int taken, bool source, bool mixed, Entity near, Entity holder, ProofingElement kind, int stockLeft, int capacity)
            { Held = held; Progress = progress; Taken = taken; Source = source; Mixed = mixed; Near = near; Holder = holder; Kind = kind; StockLeft = stockLeft; Capacity = capacity; }
        }

        Projection Project(Zone zone, int now)
        {
            if (!Standing(zone)) return new Projection(Held, Progress, 0, false, false, null, null, null, 0, 0);
            int from = CatchStart;
            var at = zone.GetEntityCell(ParentEntity);
            var near = ProofingSources.Find(zone, at, out var kind);
            if (near == null) return new Projection(Held, 0, 0, false, false, null, null, null, 0, 0);
            // The stock belongs to the whole source (the blob of cells around the nearest one), so every tray at it, from any edge, draws on the same supply.
            var holder = ProofingSources.StockHolder(zone, near, kind);
            bool mixed = Held > 0 && !string.IsNullOrEmpty(Element) && !string.Equals(Element, kind.Id, StringComparison.OrdinalIgnoreCase);
            // A source nobody has drawn on has no stock record yet and is full, at the capacity its stock will be made with (so what the reader promises is what the first gather gives).
            var stock = holder.GetPart<SourceStockPart>();
            int cap = stock?.Capacity ?? SourceStockPart.CapacityFor(zone, holder), available = stock != null ? stock.AvailableAt(now) : cap, left = available;
            // A pan that holds one element's catch settles nothing from a source of another until it is emptied.
            if (mixed) return new Projection(Held, 0, 0, true, true, near, holder, kind, left, cap);
            if (from < 0 || now <= from) return new Projection(Held, Progress, 0, true, false, near, holder, kind, left, cap);
            if (Held >= MaxHeld || available <= 0) return new Projection(Held, 0, 0, true, false, near, holder, kind, left, cap);
            int progress = Progress + (now - from), catches = progress / CatchTicks;
            if (catches <= 0) return new Projection(Held, progress, 0, true, false, near, holder, kind, left, cap);
            int take = Math.Min(Math.Min(catches, MaxHeld - Held), available);
            bool limited = take < catches || Held + take >= MaxHeld || available - take <= 0;
            return new Projection(Held + take, limited ? 0 : progress - catches * CatchTicks, take, true, false, near, holder, kind, available - take, cap);
        }

        /// <summary>How much the pan would hold now (read-only).</summary>
        public int HeldNow(Zone zone, int now) => Project(zone, now).Held;

        /// <summary>Brings the pan and its source up to date and commits the catch. Idempotent for the same tick. Returns how many it settled.</summary>
        public int Reconcile(Zone zone, int now)
        {
            if (!Standing(zone)) return 0;
            var p = Project(zone, now);
            int taken = ApplyProjection(p, p.Taken > 0 ? SourceStockPart.For(zone, p.Holder, now) : null, now);
            if (taken > 0) InvalidateVisibleTrays(zone);
            return taken;
        }

        int ApplyProjection(Projection p, SourceStockPart stock, int now)
        {
            int taken = 0;
            if (p.Source && !p.Mixed)
            {
                if (stock != null)
                {
                    stock.Reconcile(now);
                    taken = Math.Min(p.Taken, Math.Min(MaxHeld - Held, stock.Available));
                    stock.Available -= taken;
                }
                // An emptied pan holds no element, so it is free to settle whatever source it stands by next; the clock toward the next catch keeps running.
                Held += taken; Progress = taken == p.Taken ? p.Progress : 0;
                if (taken > 0) Element = p.Kind.Id;
            }
            LastTick = now;
            return taken;
        }

        bool StageCatch(Entity actor, Zone zone, int now, Projection p, InventoryTransaction tx)
        {
            var holder = p.Taken > 0 ? p.Holder : null;
            if (holder != null && !tx.TryClaim(holder, actor, Command))
                return Block(actor, "in-progress", "The source is already being worked.");

            var tray = ParentEntity;
            var priorStock = holder?.GetPart<SourceStockPart>();
            var stock = priorStock;
            string element = Element;
            int held = Held, last = LastTick, progress = Progress;
            int available = priorStock?.Available ?? 0, stockLast = priorStock?.LastTick ?? 0;
            tx.Do(null, () =>
            {
                if (tray.GetPart<SettlingTrayPart>() == this)
                {
                    Element = element; Held = held; LastTick = last; Progress = progress;
                }
                if (stock == null || holder.GetPart<SourceStockPart>() != stock) return;
                if (priorStock == null) holder.RemovePart(stock);
                else { stock.Available = available; stock.LastTick = stockLast; }
            });
            if (holder != null) stock = SourceStockPart.For(zone, holder, now);
            if (ApplyProjection(p, stock, now) > 0)
                tx.AfterCommit(() => InvalidateVisibleTrays(zone));
            return true;
        }

        // ── reader ──

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;

        /// <summary>What the element's catch is called, read from the blueprint's own display name. Reading never creates an entity (that would advance the factory's ID counter and fire creation events on every look).</summary>
        internal static string ReagentName(ProofingElement kind)
        {
            if (kind == null) return "reagent";
            var blueprint = string.IsNullOrEmpty(kind.Collects) ? null : HarvestablePart.Factory?.GetBlueprint(kind.Collects);
            if (blueprint != null && blueprint.Parts.TryGetValue("Render", out var render) && render.TryGetValue("DisplayName", out var name) && !string.IsNullOrEmpty(name)) return name;
            return kind.Label + " reagent";
        }

        public string DescribeState(DescribeContext context)
        {
            var zone = context.Zone ?? ParentEntity?.SpatialZone;
            var held = ProofingRegistry.ById(Element);
            string heldNote = Held > 0 ? " It holds " + Held + " " + ReagentName(held) + "." : "";
            if (!Standing(zone)) return Held > 0 ? heldNote.TrimStart() : null;
            int now = WorldClock.CurrentTick; var p = Project(zone, now);
            if (!p.Source) return "There is nothing near enough to settle from." + heldNote;
            string name = ReagentName(p.Kind), source = p.Near.GetDisplayName();
            if (p.Mixed) return "It holds " + Held + " " + ReagentName(held) + ", and the " + source + " beside it gives off something else. It settles nothing more until you empty it.";
            string look = SourceStockPart.Look(p.StockLeft + p.Taken, p.Capacity);
            string amount = p.Taken == 0 ? "Holds " + Held
                : (Held > 0 ? "Holds " + Held + ". " : "") + "Ready to gather " + p.Held;
            string next = p.Held >= MaxHeld ? " The tray is full. Gather some to make room." : NextCatch(now, p, " The next is ");
            return "Settling " + name + " from the " + source + ". " + amount + " (it takes " + MaxHeld + "). The source looks " + look + "." + next;
        }

        /// <summary>How to use the tray, what it needs and what it gives, from the live constants (the owner, 2026-11-21). The "right now" line is built from <see cref="AddRows"/>'s rows.</summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            bool standing = !PackableFixturePart.IsInertKit(ParentEntity) && ParentEntity?.SpatialZone != null;
            if (!standing)
            {
                if (Held > 0) guide.How.Add("Choose Gather in your pack to take what is in the tray.");
                guide.How.Add($"Set it down within {ProofingSources.Reach} cells of a source. The Set down menu shows what it will catch.");
                if (Held == 0) guide.How.Add("Once it collects material, choose Gather beside the tray or from your pack after picking it up.");
                guide.Needs.Add("a steam vent, ash bed, frost vent, ice sheet, or pool of brine, acid or mire");
            }
            else guide.How.Add("Press C, point toward the tray and choose Gather.");
            guide.Limits.Add($"It collects about one reagent every half day and holds up to {MaxHeld}.");
            guide.Notes.Add("Steam vents and ash beds give vent scale. Frost vents and ice sheets give rime flakes. Brine gives brine crust. Acid and mire give acid crust.");
            guide.Notes.Add($"A source holds {SourceStockPart.MinCapacity} to {SourceStockPart.MaxCapacity} grains and recovers one per day. Scraping and settling draw from the same supply.");
            guide.Notes.Add("A tray collects one kind of reagent at a time. Its catch cannot be sold.");
            guide.WhyNot = standing ? "you are not beside it" : "set down the tray to collect more";
        }

        /// <summary>When the next catch is due, in the time of day the sidebar shows and never a tick count; empty when nothing more is coming (full pan or a spent source: the look already says that).</summary>
        string NextCatch(int now, Projection p, string lead)
        {
            if (!p.Source || p.Held >= MaxHeld || p.StockLeft == 0) return "";
            int remaining = CatchTicks - p.Progress; if (remaining < 0) remaining = 0;
            if (remaining <= SoonTicks) return lead + "due soon.";
            return lead + "due around " + WorldClock.BandName(WorldClock.GetBand(now + remaining), WorldMap.GetDepth(ParentEntity?.SpatialZone?.ZoneID)) + ".";
        }

        // ── the verb ──

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == InstallEvents.BeforeUninstall)
            {
                var zone = e.GetParameter<Zone>("Zone");
                if (!Standing(zone)) return true;
                var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
                int now = WorldClock.CurrentTick;
                return tx != null && StageCatch(e.GetParameter<Entity>("Actor"), zone, now, Project(zone, now), tx);
            }
            if (e.ID == "GetInventoryActions") { AddRows(e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone") ?? e.GetParameter<Entity>("Actor")?.SpatialZone, e.GetParameter<InventoryActionList>("Actions")); return true; }
            string command = e.ID == "InventoryAction" ? e.GetStringParameter("Command") : null;
            if (command == Command || IsUnpack(command))
            {
                var actor = e.GetParameter<Entity>("Actor"); var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
                if (Take(actor, zone, command, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) { e.Handled = true; return false; }
            }
            return true;
        }

        // Pickup has already charged the source. A packed tray uses the saved material
        // even after the traveler reaches a different kind of ground.
        string PackedChoice(Entity actor, Zone zone, out int amount)
        {
            amount = 0;
            if (Held <= 0 || Held > MaxHeld || !PackableFixturePart.CanUnload(actor, zone, this)) return null;
            var kind = ProofingRegistry.ById(Element);
            var factory = HarvestablePart.Factory;
            if (factory == null || string.IsNullOrEmpty(kind?.Collects)) return null;
            int unit = SiftableStockPart.Weight(factory, kind.Collects);
            if (unit <= 0) return null;
            var pack = actor.GetPart<InventoryPart>();
            amount = pack.MaxWeight < 0 ? Held : Math.Min(Held, Math.Max(0, pack.MaxWeight - pack.GetCarriedWeight()) / unit);
            var kit = ParentEntity.GetPart<PackableFixturePart>();
            return $"{UnpackPrefix}{PreparationActions.Escaped(ParentEntity)}|{PreparationActions.Escaped(actor)}|"
                + $"{kit.PlacementSerial},{LastTick},{Progress},{Held},{amount}|{Uri.EscapeDataString(Element)}|{Uri.EscapeDataString(kind.Collects)}";
        }

        void AddRows(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || actor == null || zone == null) return;
            if (!Standing(zone))
            {
                string choice = PackedChoice(actor, zone, out int amount);
                if (choice == null) return;
                string label = "gather the " + ReagentName(ProofingRegistry.ById(Element));
                if (amount == 0)
                    actions.AddDisabled("UnpackTray", label, "no-room", "Make room in your pack. The material stays in the tray.", 'g', 20);
                else
                    actions.AddActionWithHint("UnpackTray", $"{label} ({amount})", choice,
                        amount < Held ? $"Room for {amount} of {Held}. The rest stays in the tray." : "Take the material and keep the tray packed.",
                        'g', 20, false, ActionTime.OneAction);
                return;
            }
            if (!WorldResourceActions.Nearby(actor, ParentEntity, zone)) return;
            var p = Project(zone, WorldClock.CurrentTick);
            var kind = p.Held > 0 ? ProofingRegistry.ById(Element) ?? p.Kind : p.Kind;
            const string hint = "Move as much as fits into your pack. The rest stays in the tray.";
            if (p.Held > 0) actions.AddActionWithHint("GatherTray", "gather the " + ReagentName(kind) + " (" + p.Held + ")", Command, hint, 'g', 20, false, ActionTime.OneAction);
            else if (!p.Source) actions.AddDisabled("GatherTray", "gather the reagent", "no-source", "There is nothing near enough to settle from. Move it within two cells of a steam vent, a frost vent, or a pool of brine, acid or mire.", 'g', 20);
            else actions.AddDisabled("GatherTray", "gather the reagent", "empty", p.StockLeft == 0 ? "The source is spent for now. It gives a little more each day." : "Nothing in it yet. It settles at most one every half day." + NextCatch(WorldClock.CurrentTick, p, " The next is "), 'g', 20);
        }

        bool Take(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (actor == null || zone == null || pack == null) return false;
            bool packed = IsUnpack(command);
            int quoted = 0;
            var owner = ParentEntity;
            var kit = owner?.GetPart<PackableFixturePart>();
            var saved = (owner?.ID, actor.ID, kit?.PlacementSerial, Element, Held, LastTick, Progress);
            bool Reachable() => ParentEntity == owner && actor.GetPart<InventoryPart>() == pack
                && (packed ? PackableFixturePart.CanUnload(actor, zone, this) && owner.GetPart<PackableFixturePart>() == kit
                    && (owner.ID, actor.ID, kit?.PlacementSerial, Element, Held, LastTick, Progress) == saved
                    : Standing(zone) && WorldResourceActions.Nearby(actor, owner, zone));
            if (!Reachable()) return Block(actor, "invalid-context", "You cannot reach the tray now.");
            if (packed && (tx == null || PackedChoice(actor, zone, out quoted) != command || quoted == 0))
                return Block(actor, "changed-catch", "The material or the room in your pack changed. Check the tray again.");
            int now = WorldClock.CurrentTick;
            var before = Project(zone, now); if (before.Held <= 0) return Block(actor, "empty", "There is nothing in the tray.");
            bool own = tx == null; tx ??= new InventoryTransaction();
            try
            {
                if (!tx.TryClaim(ParentEntity, actor, Command) || !tx.TryClaim(actor, actor, Command)) return Block(actor, "in-progress", "The tray is already being worked.");
                var holder = before.Holder;
                if (holder != null && !tx.TryClaim(holder, actor, Command)) return Block(actor, "in-progress", "The source is already being worked.");
                var kind = ProofingRegistry.ById(Element) ?? before.Kind;
                var reagent = kind == null ? null : HarvestablePart.Factory?.CreateEntity(kind.Collects);
                if (reagent == null || reagent.BlueprintName != kind.Collects) return Block(actor, "no-reagent", "The tray holds nothing you can take.");
                if (!Reachable())
                    return Block(actor, "invalid-context", "You cannot reach the tray now.");
                before = Project(zone, now);
                if (before.Holder != holder || (ProofingRegistry.ById(Element) ?? before.Kind) != kind)
                    return Block(actor, "changed-source", "The catch changed before you could take it.");
                int unit = Math.Max(1, HandlingService.GetWeight(reagent)), room = pack.MaxWeight < 0 ? int.MaxValue : Math.Max(0, (pack.MaxWeight - pack.GetCarriedWeight()) / unit);
                int give = Math.Min(before.Held, Math.Min(room, reagent.GetPart<StackerPart>()?.MaxStack ?? 1));
                if (packed && give != quoted) return Block(actor, "changed-catch", "The amount that fits changed. Check the tray again.");
                if (give <= 0) return Block(actor, "no-room", "There is nothing in the tray you can carry.");
                if (reagent.GetPart<StackerPart>() != null) reagent.GetPart<StackerPart>().StackCount = give;
                var receipt = InventoryTransferSnapshot.Capture(pack, reagent);
                tx.Do(null, receipt.Restore);
                if (!receipt.Apply(() => pack.AddObject(reagent)) || !receipt.ClaimChanges(tx, actor, Command)) return Block(actor, "no-room", "You cannot carry it.");
                var after = Project(zone, now);
                if (!Reachable() || after.Holder != holder || after.Held < give || (ProofingRegistry.ById(Element) ?? after.Kind) != kind)
                    return Block(actor, "changed-source", "The catch changed before you could take it.");
                if (packed)
                {
                    // Leave later listeners' independent changes intact if they veto this transfer.
                    receipt.WatchChangedOwners(tx);
                    tx.BeforeCommit(() => Reachable() && ProofingRegistry.ById(Element) == kind
                        && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight));
                    tx.ApplyAtCommit(() => { Held -= give; if (Held == 0) Element = ""; },
                        () => { Held = saved.Held; Element = saved.Element; });
                }
                else
                {
                    if (!StageCatch(actor, zone, now, after, tx)) return false;
                    Held -= give;
                    if (Held == 0) Element = "";
                }
                string label = ReagentName(kind);
                tx.AfterCommit(() =>
                {
                    if (!packed)
                    {
                        var cell = zone.GetEntityCell(owner);
                        ZoneRenderHooks.MarkCellDirty(cell, "Settling tray emptied");
                        EntityVisualHooks.EmitTool(actor, zone, cell, ToolGesture.GatherTray, kind.Collects);
                    }
                    MessageLog.Add((packed ? "You take " : "You lift the pan and take ") + give + " " + label + "." + (after.Held > give ? " " + (after.Held - give) + " stay in the tray: your pack is full." : ""));
                    Diag.Record("furniture", "TrayGathered", actor, owner, new { taken = give, left = after.Held - give, element = kind.Id });
                });
                if (own) tx.Commit();
                return true;
            }
            finally { if (own) tx.Rollback(); }
        }

        bool Block(Entity actor, string code, string message)
        {
            MessageLog.Add(message);
            Diag.Record("furniture", "SettlingTrayRefused", actor: actor, target: ParentEntity, payload: new { code });
            return false;
        }
    }
}
