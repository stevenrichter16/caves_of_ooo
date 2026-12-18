using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>The finite plate on a Brine Lens. Dry High Sun can lift its top layer once.</summary>
    public sealed class BrineRimStockPart : Part, IDescribeState, IInventoryActionReceiptOwner
    {
        internal const string Site = "Overworld.17.13.0";
        internal const string Ground = "SaltCrust";
        const string Action = "ScrapeDryBrineCrust|", Peel = "PeelBrineCrust|";
        const int X = 40, Y = 14;

        public override string Name => "BrineRimStock";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 38;
        public bool Spent;
        // Spent takes precedence, including on saves from before the loose layer.
        public bool Peeled;

        internal static bool TryInstall(Zone zone, OverworldZoneManager manager)
        {
            if (!Supported(zone, manager) || manager.CachedZones.ContainsKey(Site)
                || BrineDistillation.QualifiedCrust(manager.Factory) == null
                || zone.GetReadOnlyEntitiesWithPart<BrineRimStockPart>().Count != 0) return false;

            var rim = zone.GetCell(X, Y);
            var approach = zone.GetCell(X, Y - 1);
            var landing = zone.GetCell(X, Y - 2);
            var poolCell = zone.GetCell(X, Y + 1);
            if (!Open(zone, rim) || !Open(zone, approach) || !Open(zone, landing)
                || !BareSand(approach) || !BareSand(landing) || rim.Objects.Count != 2) return false;

            var crust = TopCrust(zone, rim);
            var pool = poolCell.Objects.LastOrDefault(item => item.BlueprintName == "BrinePool");
            if (!FixedTerrain(zone, crust) || rim.Objects.Count(item => item.BlueprintName == "Sand") != 1
                || !FixedTerrain(zone, pool) || pool.GetPart<LiquidPoolPart>() is not { Volume: 90, LiquidId: "brine" })
                return false;

            crust.AddPart(new BrineRimStockPart());
            return true;
        }

        static bool Supported(Zone zone, OverworldZoneManager manager)
            => zone?.ZoneID == Site && manager?.WorldMap != null
                && manager.WorldMap.GetBiome(17, 13) == BiomeType.Beating && manager.WorldMap.GetPOI(17, 13) == null;

        static bool Open(Zone zone, Cell cell, Entity actor = null)
            => cell is { IsInterior: false } && !cell.BlocksMovement(actor) && !PlacementCheck.Hazard(zone, cell, actor);

        static bool BareSand(Cell cell) => cell.Objects.Count == 1 && cell.Objects[0].BlueprintName == "Sand";

        static bool FixedTerrain(Zone zone, Entity item)
            => WorldResourceActions.Ground(item, zone) && item.HasTag("Terrain") && !item.HasTag("Creature")
                && item.GetPart<RenderPart>() is { Visible: true }
                && item.GetPart<PhysicsPart>() is { Solid: false, Takeable: false };

        static Entity TopCrust(Zone zone, Cell cell)
        {
            var target = WorldInteractionSystem.ResolveTarget(cell);
            return target?.BlueprintName == Ground && zone.GetEntityCell(target) == cell ? target : null;
        }

        bool CurrentSite(Zone zone, out Cell cell)
        {
            cell = null;
            var manager = WorldLocationContext.For(zone);
            if (!Supported(zone, manager) || manager.ActiveZone != zone || TurnManager.Active == null
                || !manager.CachedZones.TryGetValue(Site, out var current) || current != zone
                || !FixedTerrain(zone, ParentEntity) || ParentEntity.GetPart<BrineRimStockPart>() != this
                || ParentEntity.Parts.Count(part => part is BrineRimStockPart) != 1
                || zone.GetReadOnlyEntitiesWithPart<BrineRimStockPart>().Count != 1) return false;
            cell = zone.GetEntityCell(ParentEntity);
            return cell is { IsInterior: false } && cell == zone.GetCell(X, Y);
        }

        enum RimState { Absent, Wet, Dry, Lifted, Spent }

        internal bool ClockChangesAppearance(Zone zone, int previous, int tick)
            => previous < 0 || !Spent && State(zone, previous) != State(zone, tick);

        RimState State(Zone zone) => State(zone, WorldClock.CurrentTick);

        RimState State(Zone zone, int tick)
        {
            if (!CurrentSite(zone, out var cell)) return RimState.Absent;
            if (Spent) return RimState.Spent;
            var weather = RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion);
            if (!weather.Valid) return RimState.Absent;
            if (!Dry(zone, cell, weather)) return RimState.Wet;
            return !Peeled && weather.Season == 1 ? RimState.Lifted : RimState.Dry;
        }

        static bool Dry(Zone zone, Cell cell, RegionalWeather.Observation weather)
            => weather.Valid && !weather.Raining && Open(zone, cell);

        public bool IsWorkable(Zone zone) => State(zone) is RimState.Dry or RimState.Lifted;

        internal (string Glyph, string Color) Appearance(Zone zone) => State(zone) switch
        {
            RimState.Wet => (":", "&y"),
            RimState.Dry => ("*", "&W"),
            RimState.Lifted => ("+", "&W"),
            RimState.Spent => ("-", "&w"),
            _ => default
        };

        public string DescribeState(DescribeContext context) => State(context.Zone ?? ParentEntity?.SpatialZone) switch
        {
            RimState.Wet => "The rim is wet. Come back when it dries.",
            RimState.Lifted => "High Sun has lifted a thin flake. Peel it by hand, then use a scraper for the hard crust underneath.",
            RimState.Dry when Peeled => "One hard layer remains. Stand beside it with a scraper to take it.",
            RimState.Dry => "Use a scraper to take the crust now. In dry High Sun you can peel an extra layer first.",
            RimState.Spent => "A scrape mark remains on the rim. The loose flake is gone.",
            _ => null
        };

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<BrineRimStockPart>() == this
            && (command?.StartsWith(Action, StringComparison.Ordinal) == true
                || command?.StartsWith(Peel, StringComparison.Ordinal) == true);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                var rows = e.GetParameter<InventoryActionList>("Actions");
                RouteWorkMenu.Rows(ParentEntity, actor, zone, rows, Choices(actor, zone, rows), true);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command")) && RouteWorkMenu.Act(ParentEntity, e))
            {
                e.Handled = true;
                return false;
            }
            return true;
        }

        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Zone zone, InventoryActionList rows)
        {
            var stage = State(zone);
            if (stage is not (RimState.Dry or RimState.Lifted) || !RouteWorkMenu.ActorReady(actor, zone)) yield break;
            bool peel = stage == RimState.Lifted;
            bool wasPeeled = Peeled;
            var owner = ParentEntity;
            var cell = zone.GetEntityCell(owner);
            var origin = zone.GetEntityCell(actor);
            var pack = actor.GetPart<InventoryPart>();
            var factory = WorldLocationContext.For(zone).Factory;
            var clock = TurnManager.Active;
            int tick = clock.TickCount;
            var blueprint = BrineDistillation.QualifiedCrust(factory);
            if (blueprint == null || pack == null || origin == null || !InReach()) yield break;
            var tool = peel ? null : pack.Objects.FirstOrDefault(SoundScraper);
            string label = peel ? "Peel loose brine crust" : "Scrape dry brine crust";
            if (!peel && tool == null)
            {
                rows.AddDisabled("RouteWork", label, "no_scraper", "Carry a working scraper to take the hard layer.", priority:19).AtCell(X, Y);
                yield break;
            }
            // QualifiedCrust verifies the weight. Keep the receipt's capacity
            // check too, in case the load changes while the menu is open.
            bool Fits() => pack.MaxWeight < 0 || pack.GetCarriedWeight() < pack.MaxWeight;
            if (!Fits())
            {
                rows.AddDisabled("RouteWork", label, "pack_full", "Make room for 1 lb of brine crust.", priority:19).AtCell(X, Y);
                yield break;
            }

            var sameOwner = RouteWorkMenu.Identity(owner);
            var sameTool = peel ? null : RouteWorkMenu.Identity(tool);
            string key = (peel ? Peel : Action) + owner.ID;
            InventoryUnitOutputReceipt output = null;

            bool SoundScraper(Entity item) => item?.GetPart<ScraperPart>() is { } scraper && scraper.ParentEntity == item
                && item.Parts.Count(part => part is ScraperPart) == 1 && MaterialScreeningWorkReceipt.IsSoundCarriedTool(actor, owner, item, zone);
            bool InReach() => RouteWorkMenu.Visible(cell) && zone.GetEntityCell(actor) == origin && Open(zone, origin, actor)
                && Math.Abs(origin.X - cell.X) + Math.Abs(origin.Y - cell.Y) == 1;
            bool Context() => TurnManager.Active == clock && clock.TickCount == tick && CurrentSite(zone, out var at) && at == cell
                && actor.GetPart<InventoryPart>() == pack && sameOwner() && (peel || sameTool() && SoundScraper(tool)) && InReach()
                && Dry(zone, cell, RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion))
                && BrineDistillation.QualifiedCrust(factory) == blueprint;
            bool Before() => !Spent && Peeled == wasPeeled && Fits() && Context();
            bool After() => Spent == !peel && Peeled == (peel || wasPeeled) && Context()
                && output?.Current() == true && BrineDistillation.CrustPayload(output.Recipient);

            yield return new RouteWorkMenu.Entry
            {
                Actor = actor, Zone = zone, Cell = cell, Claims = peel ? Array.Empty<Entity>() : new[] { tool }, Key = key,
                Label = label,
                Hint = peel ? "Take one flake by hand. The hard layer stays for scraping."
                    : wasPeeled ? "Take the last crust. Press it into an empty flask for shock protection."
                    : "Take one crust now, or wait for dry High Sun to peel an extra layer first.",
                Before = Before, After = After,
                Apply = tx =>
                {
                    var crust = factory.CreateEntity(BrineDistillation.CrustBlueprint);
                    if (!BrineDistillation.CanonicalCrust(crust) || crust.SpatialZone != null
                        || pack.Objects.Concat(pack.EquippedItems.Values).Any(item => item.ID == crust.ID)
                        || zone.GetReadOnlyEntities().Any(item => item.ID == crust.ID) || !Before()) return false;

                    tx.Do(() => { if (peel) Peeled = true; else Spent = true; }, () =>
                    {
                        if (ParentEntity == owner && owner.GetPart<BrineRimStockPart>() == this
                            && output is not { RetractedUnit: false })
                        {
                            if (peel) Peeled = wasPeeled;
                            else Spent = false;
                        }
                    });
                    return InventoryUnitOutputReceipt.TryPlace(pack, actor, crust, tx, key, out output);
                },
                Publish = () =>
                {
                    Noise.Mark(actor);
                    ZoneRenderHooks.MarkCellDirty(cell, "Brine rim harvested");
                    MessageLog.Add(peel ? "You peel one brine crust by hand. A hard layer remains for scraping."
                        : "You scrape one brine crust from the dry rim.");
                }
            };
        }
    }
}
