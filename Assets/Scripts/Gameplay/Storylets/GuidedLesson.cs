using System;
using System.Collections.Generic;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>Optional instruction for ordinary actions. The native quest ledger owns acceptance and completion.</summary>
    public sealed class GuidedLesson
    {
        public const string Supper = "LearnSupperAtSill";
        public const string Rest = "LearnCampRest";
        public const string Plant = "LearnFirstPlanting";
        public const string Fish = "LearnCastNet";
        public const string Forge = "LearnForgeWeapon";
        public const string Trade = "LearnMarket";
        public const string Freight = "LearnLocalFreight";
        const string TrackingKey = "Learn.Tracked";
        public readonly string Id, Subject, Title, Outcome;
        public readonly Func<Entity, LessonStep> Next;
        GuidedLesson(string id, string subject, string title, string outcome, Func<Entity, LessonStep> next)
        { Id = id; Subject = subject; Title = title; Outcome = outcome; Next = next; }

        public static readonly IReadOnlyList<GuidedLesson> All = Array.AsReadOnly(new[] {
            new GuidedLesson(Supper, "Cooking", "Supper at Sill", "Sill’s village oven offers one raw hearthbulb. Cook it for supper, or use raw food and a fire you find elsewhere.", SupperStep),
            new GuidedLesson(Rest, "Camp", "A place to rest", "Find a campfire and recover your health. An ordinary rest passes 60 turns.", RestStep),
            new GuidedLesson(Plant, "Growing food", "Your first planting", "Plant one seed. The crop stays where you plant it and grows as game time passes.", PlantStep),
            new GuidedLesson(Fish, "Fishing", "Read the rings", "Weave or borrow a cast net and land one fish from an active shoal.", FishStep),
            new GuidedLesson(Forge, "Smithing", "A weapon of your own", "Choose the head, haft, and binding at a forge. Your choices become the finished weapon.", ForgeStep),
            new GuidedLesson(Trade, "Trading", "Your first exchange", "Buy, sell, or barter something you choose. Review the price before you commit.", TradeStep),
            new GuidedLesson(Freight, "Hauling", "Hire a local porter", "Pack a real clay shipment, agree a fare, and have the porter deliver it to the receiving shelf.", FreightStep)
        });

        // A self-directed lesson is never a promise to a giver in the world's ending ledger.
        internal static bool IsLesson(string id)
        {
            foreach (var lesson in All) if (lesson.Id == id) return true;
            return false;
        }

        public static GuidedLesson Tracked(Entity actor)
        {
            string id = actor?.GetProperty(TrackingKey);
            if (id == null || actor != StoryletPart.LocalPlayer || StoryletPart.Current?.IsQuestActive(id) != true) return null;
            foreach (var lesson in All) if (lesson.Id == id) return lesson;
            return null;
        }

        public void Toggle(Entity actor)
        {
            var journal = StoryletPart.Current;
            if (actor == null || actor != StoryletPart.LocalPlayer || journal == null || journal.IsQuestCompleted(Id)) return;
            if (Tracked(actor) == this) { actor.Properties.Remove(TrackingKey); return; }
            if (!journal.IsQuestActive(Id)) journal.StartQuest(new QuestState { QuestId = Id, EnteredStageAtTurn = TurnManager.Active?.TickCount ?? 0 });
            actor.Properties[TrackingKey] = Id;
        }

        // Track selection only controls guidance. An accepted lesson can finish while another is pinned.
        internal static void Accomplish(Entity actor, string id)
        {
            var journal = StoryletPart.Current;
            if (actor == null || actor != StoryletPart.LocalPlayer || journal?.IsQuestActive(id) != true) return;
            if (actor.GetProperty(TrackingKey) == id) actor.Properties.Remove(TrackingKey);
            journal.CompleteQuest(id, actor);
        }

        static Entity InPack<T>(Entity actor) where T : Part
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (pack != null)
                foreach (var item in pack.Objects)
                    if (item?.HasPart<T>() == true && pack.CanConsumeOne(item)) return item;
            return null;
        }

        static Cell Nearest<T>(Entity actor, Func<Entity, bool> eligible) where T : Part
        {
            var zone = actor?.SpatialZone;
            var here = zone?.GetEntityCell(actor);
            Cell best = null;
            int distance = int.MaxValue;
            if (here == null) return null;
            foreach (var item in zone.GetReadOnlyEntitiesWithPart<T>())
            {
                if (!eligible(item)) continue;
                foreach (var cell in zone.GetOccupiedCells(item))
                {
                    if (!WorldResourceActions.DisclosedGroundOccupant(item, zone, cell)) continue;
                    int d = Range(here, cell);
                    if (d < distance) { best = cell; distance = d; }
                }
            }
            return best;
        }

        static int Range(Cell a, Cell b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        static string Bearing(int dx, int dy) => (dy < 0 ? "north" : dy > 0 ? "south" : "") + (dx < 0 ? "west" : dx > 0 ? "east" : "");

        static LessonStep Approach(Entity actor, Cell cell, string place, string action)
        {
            var here = actor.SpatialZone.GetEntityCell(actor);
            int distance = Range(here, cell);
            return new LessonStep(distance <= 1 ? action : "Walk " + Bearing(cell.X - here.X, cell.Y - here.Y) + " to " + place + " (" + distance + " tiles).", cell);
        }

        static LessonStep TravelTo(Entity actor, string destination, string name)
        {
            var zone = actor?.SpatialZone;
            var here = zone?.GetEntityCell(actor);
            if (here == null) return new LessonStep("Travel to " + name + " on the world map.");
            bool map = WorldMap.IsWorldMapZoneID(zone.ZoneID);
            var (x,y,z) = WorldMap.FromZoneID(zone.ZoneID);
            if (map) (x,y) = WorldMap.ZoneCellToWorldCell(here.X, here.Y);
            if (z > 0) return new LessonStep("Return to the surface, then travel to " + name + ".");
            var (sx,sy,_) = WorldMap.FromZoneID(destination);
            var (mx,my) = WorldMap.WorldCellToZoneCell(sx,sy);
            var mapCell = map ? zone.GetCell(mx,my) : null;
            string direction = Bearing(sx-x,sy-y);
            if (map && x == sx && y == sy) return new LessonStep("Enter " + name + " (>).", mapCell);
            return new LessonStep((map ? "Travel " : "Open the world map (<). Travel ") + direction + " to " + name + " (" + sx + ", " + sy + ").", mapCell);
        }

        static LessonStep SupperStep(Entity actor)
        {
            Entity food = InPack<CookablePart>(actor);
            var zone = actor?.SpatialZone;
            if (food == null)
            {
                var loose = Nearest<CookablePart>(actor, e => e.GetPart<PhysicsPart>()?.Takeable == true);
                if (loose != null) return Approach(actor, loose, "the raw food", "Stand on the raw food, then pick it up with G.");
                if (actor?.GetIntProperty(SupperProvision.Claimed) > 0)
                    return new LessonStep("Bring another raw ingredient. Hearthbulbs and fresh lake perch can both be cooked.");
                if (zone?.ZoneID != WorldMap.StartingZoneID) return TravelTo(actor, WorldMap.StartingZoneID, "Sill");
                var oven = Nearest<OvenSitePart>(actor, e => SupperProvision.IsVillageOven(e, zone));
                if (oven != null) return Approach(actor, oven, "the village oven", "Use C on the oven. Choose Take a hearthbulb for supper.");
                // The village oven is a public landmark. Directions tell how to reach it, but its tile is marked only in sight.
                foreach (var e in zone.GetReadOnlyEntitiesWithPart<OvenSitePart>())
                    if (SupperProvision.IsVillageOven(e, zone) && zone.GetEntityCell(actor) is Cell here && zone.GetEntityCell(e) is Cell at)
                        return new LessonStep("Find the village oven " + Bearing(at.X-here.X,at.Y-here.Y) + " of you for a free hearthbulb.");
                return new LessonStep("Find raw food to cook. Try a hearthbulb from a ripe crop or a fresh lake perch.");
            }
            string name = InventoryPart.GetUnitDisplayName(food);
            if (zone?.GetEntityCell(actor) != null)
            {
                foreach (var source in CookingService.StationsBeside(actor, zone))
                    foreach (var cell in zone.GetOccupiedCells(source))
                        if (WorldResourceActions.DisclosedGroundOccupant(source, zone, cell))
                            return new LessonStep("Open your pack (I). Select " + name + " and choose Cook.", cell);
                var oven = Nearest<OvenSitePart>(actor, e => e.GetPart<OvenSitePart>().WorkingSite(zone) != null);
                var fire = Nearest<CampfirePart>(actor, CookingService.HasCookingHeat);
                var here = zone.GetEntityCell(actor);
                if (fire != null && (oven == null || Range(here,fire) < Range(here,oven))) return Approach(actor, fire, "the cooking fire", "Select " + name + " in your pack and choose Cook.");
                if (oven != null) return Approach(actor, oven, "the working oven", "Select " + name + " in your pack and choose Cook.");
            }
            return new LessonStep("Carry " + name + " to a working oven or hot campfire. You can also build a campfire on an empty tile and stoke it with timber.");
        }

        static LessonStep RestStep(Entity actor)
        {
            var zone = actor?.SpatialZone;
            var fire = Nearest<CampfirePart>(actor, e => e.GetPart<PhysicsPart>()?.Takeable == false
                && !PackableFixturePart.IsInertKit(e) && (e.GetPart<CampfirePart>().AllowRest || e.HasPart<HearthRestPart>()));
            if (fire == null) return new LessonStep("Find a campfire, or use C on an empty tile to build one. Stoke a new fire with salvaged timber.");
            if (Range(zone.GetEntityCell(actor),fire)<=1)
            {
                foreach (var item in fire.Occupants)
                {
                    if (item.GetPart<HearthRestPart>() is not HearthRestPart hearth) continue;
                    var rows = new InventoryActionList();
                    hearth.AddUseRows(actor, zone, rows);
                    foreach (var row in rows.Actions)
                    {
                        if (row.IsDisabled) return new LessonStep(row.DisabledReason + " Examine the hearth for fuel and rest options.",fire);
                        if (row.Command == HearthRestPart.RestCommand)
                            return new LessonStep("Use C on the hearth and choose " + row.Display + ". Resting spends time and fuel.",fire);
                    }
                }
            }
            return Approach(actor, fire, "the campfire", "Use C on the campfire and choose Rest. If another object is on top, choose Everything here, then campfire.");
        }

        static LessonStep FishStep(Entity actor)
        {
            var zone = actor?.SpatialZone;
            if (InPack<CastNetPart>(actor) == null)
                return new LessonStep("Weave a cast net from two knotflax cord in Crafting, or get a ready-made net.");
            var here = zone?.GetEntityCell(actor);
            if (here != null)
            {
                var marks = new Dictionary<Cell,FishPond.Activity>();
                FishPond.FillShoreMarks(zone, here, WorldClock.CurrentTick, marks);
                Cell best = null;
                foreach (var mark in marks)
                    if (mark.Value == FishPond.Activity.Active && (best == null || Range(here,mark.Key) < Range(here,best))) best=mark.Key;
                if (best != null) return Approach(actor,best,"the fish rings","Stand on dry bank beside the rings. Use the cast net from your pack.");
            }
            return new LessonStep("Walk the bank of a freshwater pond. Look for strong fish rings. Quiet water and faint rings need time to recover.");
        }

        static LessonStep ForgeStep(Entity actor)
        {
            bool blade=false, haft=false, binding=false;
            var pack=actor?.GetPart<InventoryPart>();
            if (pack!=null)
                foreach (var item in pack.Objects)
                {
                    switch (item?.GetPart<WeaponComponentPart>()?.Slot)
                    {
                        case "Blade": blade=true; break;
                        case "Haft": haft=true; break;
                        case "Binding": binding=true; break;
                    }
                }
            if (!blade) return new LessonStep("Get a weapon head or blade component. Look for loose components at a smithy or check a merchant’s stock.");
            if (!haft) return new LessonStep("Shape a haft from one salvaged timber in Crafting, or bring a ready-made haft.");
            if (!binding) return new LessonStep("Braid one knotflax cord into a binding in Crafting, or bring a ready-made binding.");
            var forge=Nearest<ForgePart>(actor,e=>true);
            if (forge!=null) return Approach(actor,forge,"the forge","Use C on the forge. Pick a head, haft and binding, then choose Craft with selected items.");
            return new LessonStep("Take the three parts to a tinker's forge. You can find one in Sill.");
        }

        static LessonStep TradeStep(Entity actor)
        {
            var merchant=Nearest<TraderPart>(actor,e=>!CombatSystem.IsDeathHandled(e) && !TradeSystem.TraderUnableToTrade(e,out _));
            return merchant==null ? new LessonStep("Visit a market. Sill has merchants you can talk to about trade.")
                : Approach(actor,merchant,"the trader","Talk to the trader and choose Trade. Select one item to buy or sell and confirm the quoted price.");
        }

        static LessonStep FreightStep(Entity actor)
        {
            var zone=actor?.SpatialZone;
            if (zone?.ZoneID != GleanersDistrict.SurfaceID)
                return TravelTo(actor, GleanersDistrict.SurfaceID, "the Gleaners’ district");
            var post=Nearest<LocalPorterLedgerPart>(actor,e=>e.BlueprintName=="GleanersLoadingMarker");
            if (post==null)
            {
                foreach (var ledger in zone.GetReadOnlyEntitiesWithPart<LocalPorterLedgerPart>())
                    if (ledger.BlueprintName=="GleanersLoadingMarker")
                        return new LessonStep("Find the loading marker beside the old supply cellar stairs in the Gleaners’ district.");
                return new LessonStep("There is no clay loading marker in this district. You can hide these directions or choose another lesson.");
            }
            foreach (var e in post.Occupants)
            {
                var ledger=e.GetPart<LocalPorterLedgerPart>();
                if (e.BlueprintName!="GleanersLoadingMarker" || ledger==null) continue;
                if (ledger.Active && ledger.Payer==actor)
                {
                    var label=ledger.Phase==LocalPorterPhase.Booked ? "Your box is awaiting pickup." :
                        ledger.Phase==LocalPorterPhase.Carrying ? "Your porter is carrying the box to the receiving shelf." : "Your porter is returning the box.";
                    return new LessonStep(label+" Let game turns pass. Examine the marker for delivery status.",post);
                }
                if (ledger.Active) return new LessonStep("The porter has another job. Check the loading marker again after delivery.",post);
                if (Range(zone.GetEntityCell(actor),post)<=1)
                {
                    if (ledger.TryLessonQuote(actor,zone,out var quote,out string refusal))
                        return new LessonStep("Use C on the marker and choose Hire porter. The quoted fare is "+quote.Fare+" drams.",post);
                    if (!string.IsNullOrWhiteSpace(refusal) && refusal != "Set the packed clay box at this loading marker.")
                        return new LessonStep(refusal,post);
                }
                string amount=DeliveryStoragePart.ParcelMeasureText(ledger.Shelf,zone);
                return Approach(actor,post,"the loading marker","Pack "+amount+" measures of compatible clay in the parcel box. Set it on the marker and check the hire quote.");
            }
            return new LessonStep("Look for the clay parcel loading marker.");
        }

        public static bool Suggests(Entity actor, InventoryAction row)
        {
            if (row == null || row.IsDisabled) return false;
            string cmd = row.Command;
            return Tracked(actor)?.Id switch
            {
                Supper => cmd == SupperProvision.Command || row.Name == "Cook" || cmd == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Cook,
                Rest => cmd is "RestAtCampfire" or "RestUntilNextBand" or HearthRestPart.RestCommand or HearthRestPart.BandCommand,
                Plant => cmd == "TillSoil" || cmd == "PlantSeed" || cmd?.StartsWith("PlantSeedAt|",StringComparison.Ordinal)==true || cmd == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Plant,
                Fish => row.Name == "CastNet",
                Freight => row.Name == "Hire porter" || row.Name == "Hire porter via walk",
                Forge => cmd == "CraftKit" && ForgeReady(actor),
                _ => false
            };
        }

        static bool ForgeReady(Entity actor)
        {
            var picks=CraftingMarkPart.CollectMarked(actor);
            bool head=false, haft=false, binding=false;
            foreach (var part in picks.Components)
            {
                string slot=part.GetPart<WeaponComponentPart>()?.Slot;
                head |= slot=="Blade"; haft |= slot=="Haft"; binding |= slot=="Binding";
            }
            return head && haft && binding;
        }

        static LessonStep PlantStep(Entity actor)
        {
            var seed = InPack<SeedPart>(actor);
            if (seed == null)
            {
                var loose = Nearest<SeedPart>(actor, e => e.GetPart<PhysicsPart>()?.Takeable == true);
                return loose == null ? new LessonStep("Get a seed from a farmer, a crop harvest, or a loose seed on the ground.")
                    : Approach(actor, loose, "the seed", "Stand on the seed, then pick it up with G.");
            }
            var zone = actor.SpatialZone;
            var here = zone?.GetEntityCell(actor);
            var part = seed.GetPart<SeedPart>();
            string name = InventoryPart.GetUnitDisplayName(seed);
            if (here != null)
            {
                if (part.CanPlantAt(zone,here,false)) return new LessonStep("Select " + name + " in your pack and choose Plant here.", here);
                Cell toTill = null;
                var hoe = FieldworkActions.FindHoe(actor,zone);
                for (int dy=-1;dy<=1;dy++)
                for (int dx=-1;dx<=1;dx++)
                {
                    var cell = zone.GetCell(here.X+dx,here.Y+dy);
                    if (cell?.IsVisible != true || !cell.Explored) continue;
                    if (part.CanPlantAt(zone,cell,true)) return new LessonStep("Use C on the marked bed. Choose the planting action for " + name + ".",cell);
                    if (toTill == null && hoe != null && FieldworkActions.TillableSoil(actor,zone,cell) != null) toTill=cell;
                }
                if (toTill != null) return new LessonStep("Use C on the marked grass and choose Till soil.",toTill);
            }
            return new LessonStep(part.RequireCultivatedSoil ? "Carry a wooden hoe to open grass and till a tile, or visit an existing prepared bed." : "Stand on open, plantable ground with your seed.");
        }
    }

    public readonly struct LessonStep
    {
        public readonly string Direction;
        public readonly Cell Target;
        public LessonStep(string direction, Cell target = null) { Direction = direction; Target = target; }
    }
}
